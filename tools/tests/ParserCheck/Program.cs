using RensaioBackend.Services.Downloads;
using RensaioBackend.Services.Series;
using RensaioBackend.Services.Helpers;
var cases = new (string name, decimal? want)[] {
    ("Chainsaw Man - Ch.230.cbz", 230), ("Chainsaw Man - Vol.23 Ch.229.cbz", 229), ("[MangaKatana][en] Chainsaw Man 231.cbz", 231),
    ("One Piece - Chapter 1000.cbz", 1000), ("Title Ch.12.5.cbz", 12.5m), ("Title c045.cbz", 45), ("Title - 7 v2.cbz", 7),
    ("Disc 2.cbz", 2), ("Disc Chapter 9.cbz", 9), ("Title (2020) Ch.3.cbz", 3), ("Title (2020).cbz", null), ("cover.jpg", null), ("Vol.5.cbz", null),
};
var many = new (string name, string want)[] {
    ("Chainsaw Man - Ch.12-14.cbz", "12,13,14"), ("Title Chapters 5-6.cbz", "5,6"), ("Title c7~9.cbz", "7,8,9"),
    ("Title 12-13.cbz", "12,13"), ("Title - 8.cbz", "8"), ("Title Ch.10.5-11.cbz", "10.5,11"), ("Title Ch.1-500.cbz", "1"),
    ("Title Ch.20-10.cbz", "20"), ("Title Vol.2 Ch.15.cbz", "15"), ("Title v3.cbz", ""), ("Title Ch.012.cbz", "12"), ("Title Ch.0.cbz", "0"),
    ("題名 第12話 Ch.12.cbz", "12"), ("Title Ch.12 [Group].cbz", "12"),
};
int bad = 0;
foreach (var (name, want) in many) { var got = string.Join(",", ChapterNameParser.ChaptersOf(name)); if (got != want) { Console.WriteLine($"FAIL {name}: got [{got}], want [{want}]"); bad++; } }
// a folder with real files: ranges, duplicates and noise
var dir = Path.Combine(Path.GetTempPath(), "parsercheck-" + Guid.NewGuid()); Directory.CreateDirectory(dir);
foreach (var f in new[] { "S - Ch.1.cbz", "S - Ch.2-3.cbz", "S - Ch.3.cbz", "S - cover.jpg", "S - Ch.4.txt", "S - Ch.5.CBR" }) File.WriteAllText(Path.Combine(dir, f), "");
var scan = ChapterNameParser.ScanFolder(dir);
if (string.Join(",", scan.Keys.OrderBy(k => k)) != "1,2,3,5") { Console.WriteLine("FAIL scan keys: " + string.Join(",", scan.Keys.OrderBy(k => k))); bad++; }
if (scan[3] != "S - Ch.2-3.cbz") { Console.WriteLine("FAIL first file should win for 3: " + scan[3]); bad++; }
if (ChapterNameParser.ScanFolder(Path.Combine(dir, "missing")).Count != 0) { Console.WriteLine("FAIL missing folder"); bad++; }
Directory.Delete(dir, true);
foreach (var (name, want) in cases) { var got = ChapterNameParser.ChapterOf(name); if (got != want) { Console.WriteLine($"FAIL {name}: got {got}, want {want}"); bad++; } }
// which listed chapters are real chapters
void Main_(decimal n, string? name, bool want, string label, bool frac = false, params decimal[] whole) { if (ChapterFilter.IsMainChapter(n, name, new HashSet<decimal>(whole), frac) != want) { Console.WriteLine($"FAIL filter {label}"); bad++; } }
Main_(5, "Chapter 5", true, "plain chapter"); Main_(5, null, true, "no name"); Main_(1197, "Chapter 1197: Title", true, "title");
Main_(10.5m, "Chapter 10.5", false, "half chapter next to its whole chapter", false, 10); Main_(10.5m, "Chapter 10.5", true, "half chapter allowed on request", true, 10);
Main_(1046.555m, "Chapter 1046.555", false, "nonsense fraction next to its chapter", false, 1046); Main_(1.1m, "Chapter 1.1", false, "re-upload part", false, 1);
Main_(24.1m, "Chapter 24.1", true, "part of a chapter that has no whole chapter", false, 23, 25); Main_(24.2m, "Chapter 24.2", true, "second part", false, 23, 25);
Main_(187, "Bounus.187.5", false, "bonus by name"); Main_(19, "Vol.19: Bonus: Reality Strikes", false, "volume bonus"); Main_(6, "Oneshot: Young Jump Special 6", false, "oneshot");
Main_(0, "Vol.tbd Extras", false, "extras"); Main_(4, "Vol.4 Entracte: Chambre", false, "volume extra");
Main_(12, "Chapter 12: Special Training", true, "a title that says special is still a chapter"); Main_(12, "Ch.12 - Bonus Round", true, "chapter word wins");
Main_(1, "Vol.1 Ch.1 - A Dog and a Chainsaw", true, "MangaDex style name"); Main_(230, "Vol.23 Chapter 230", true, "volume and chapter");
Main_(-1, "x", false, "negative"); Main_(0, "Prologue", true, "prologue is chapter 0");
// gap repair
static string Gaps(decimal[] listed, decimal[] held, decimal[] disk, decimal? after, int max = 25) => string.Join(",", GapRepair.Pick(listed, held, disk, after, max));
decimal[] R(int a, int b) => Enumerable.Range(a, b - a + 1).Select(n => (decimal)n).ToArray();
void Expect(string got, string want, string label) { if (got != want) { Console.WriteLine($"FAIL gap {label}: got [{got}], want [{want}]"); bad++; } }
Expect(Gaps(R(1, 20), [1, 2, 3, 7, 8], [], 8), "4,5,6", "hole between owned chapters");
Expect(Gaps(R(1, 20), [10, 11, 12], [], 12), "", "never fills before the first chapter you have");
Expect(Gaps(R(1, 20), [1, 2, 3, 7, 8], [4, 5], 8), "6", "chapters found on disk are not holes");
Expect(Gaps(R(1, 20), [1, 8], [], null), "", "no continue-after mark: normal path covers it");
Expect(Gaps(R(1, 20), [], [], 8), "", "nothing owned, nothing to repair");
Expect(Gaps(R(1, 200), [1, 150], [], 150, 5), "2,3,4,5,6", "a long hole is filled a few at a time");
Expect(Gaps([1, 2, 3.5m, 4, 5], [1, 5], [], 5), "2,3.5,4", "fractional chapters");
Expect(Gaps(R(1, 10), [1, 10], [], 5), "2,3,4,5", "only up to the continue-after mark, the rest is the normal path");
Expect(Gaps([2, 2, 3], [1, 4], [], 4), "2,3", "duplicate listings");
// extra library folders: one mount, sibling folders, nothing else accepted
{
    const string main = "/library/Manga"; string[] libs = ["Manga 18+", "Comics"];
    void Stored(string path, string want, string label) { try { var got = StorageLibraries.ToStored(main, libs, path); if (got != want) { Console.WriteLine($"FAIL lib {label}: got [{got}], want [{want}]"); bad++; } } catch (Exception e) { Console.WriteLine($"FAIL lib {label}: threw {e.Message}"); bad++; } }
    void Refused(string? path, string label) { try { var got = StorageLibraries.ToStored(main, libs, path); Console.WriteLine($"FAIL lib {label}: accepted as [{got}]"); bad++; } catch (ArgumentException) { } }
    Stored("One Piece", "One Piece", "relative stays in the main folder");
    Stored("Action/One Piece", "Action/One Piece", "relative with a category");
    Stored("/library/Manga/One Piece", "One Piece", "absolute main path becomes relative");
    Stored("/library/Manga 18+/Title", "/library/Manga 18+/Title", "extra library keeps its absolute path");
    Stored("/library/Manga 18+//Sub/Title/", "/library/Manga 18+/Sub/Title", "doubled and trailing slashes");
    Stored("\\library\\Comics\\Batman", "/library/Comics/Batman", "backslashes");
    Refused("/library/Other/Title", "a sibling folder that is not a library");
    Refused("/library/Manga 18+", "the library itself");
    Refused("/library/Manga", "the main library itself");
    Refused("/etc/passwd", "outside everything");
    Refused("/library/Manga 18+/../Other/x", "traversal out of a library");
    Refused("../x", "relative traversal");
    Refused("C:\\Windows\\x", "drive letter");
    Refused("/library/Manga 18+x/Title", "name that only starts like a library");
    Refused("/library/manga 18+/Title", "different case is a different folder");
    Refused("", "empty"); Refused(null, "null"); Refused("a\0b", "null byte");
    string lib(string[] names) => string.Join("|", StorageLibraries.CleanNames(main, names));
    void BadName(string name, string label) { try { lib([name]); Console.WriteLine($"FAIL name {label}: accepted"); bad++; } catch (ArgumentException) { } }
    Expect(lib([" Manga 18+ ", "", "Comics"]), "Manga 18+|Comics", "names are trimmed, blanks dropped");
    foreach (var (n, l) in new[] { ("../x", "traversal"), ("a/b", "slash"), ("a\\b", "backslash"), (".hidden", "leading dot"), ("..", "dots"), ("Manga", "same as the main library"), ("manga", "main library, other case"), ("C:", "drive"), ("a*b", "wildcard"), (new string('x', 101), "too long") }) BadName(n, l);
    try { lib(["A", "a"]); Console.WriteLine("FAIL name duplicate: accepted"); bad++; } catch (ArgumentException) { }
    Expect(string.Join("|", StorageLibraries.Roots(main, libs)), "/library/Manga 18+|/library/Comics", "roots are siblings of the main folder");
    Expect(StorageLibraries.LibraryOf(main, libs, "/library/Comics/Batman") ?? "main", "Comics", "library of a stored path");
    Expect(StorageLibraries.LibraryOf(main, libs, "One Piece") ?? "main", "main", "relative path is the main library");
    // emptied folders are cleaned up, but never a library folder itself
    {
        var root = Path.Combine(Path.GetTempPath(), "libcheck-" + Guid.NewGuid()); var m = Path.Combine(root, "Manga"); var adult = Path.Combine(root, "Manga 18+");
        Directory.CreateDirectory(Path.Combine(m, "Action", "Title")); Directory.CreateDirectory(Path.Combine(adult, "Title")); Directory.CreateDirectory(Path.Combine(root, "Other", "Deep"));
        string[] roots = [m, adult];
        Directory.Delete(Path.Combine(m, "Action", "Title")); StorageLibraries.DeleteEmptyAncestors(Path.Combine(m, "Action", "Title"), roots);
        Expect(Directory.Exists(Path.Combine(m, "Action")) ? "kept" : "removed", "removed", "empty category folder is removed");
        Expect(Directory.Exists(m) ? "kept" : "removed", "kept", "the main library folder stays when empty");
        Directory.Delete(Path.Combine(adult, "Title")); StorageLibraries.DeleteEmptyAncestors(Path.Combine(adult, "Title"), roots);
        Expect(Directory.Exists(adult) ? "kept" : "removed", "kept", "an extra library folder stays when empty");
        Expect(Directory.Exists(root) ? "kept" : "removed", "kept", "the parent folder stays");
        StorageLibraries.DeleteEmptyAncestors(Path.Combine(root, "Other", "Deep", "x"), roots);
        Expect(Directory.Exists(Path.Combine(root, "Other", "Deep")) ? "kept" : "removed", "kept", "folders outside the libraries are never touched");
        Directory.Delete(root, true);
    }
}
// ComicInfo values Komga reads
Expect(ComicMetadata.AgeRating(["Action", "Hentai"]), "Adults Only 18+", "adult genre");
Expect(ComicMetadata.AgeRating(["Smut"]), "Adults Only 18+", "smut");
Expect(ComicMetadata.AgeRating(["Action", "Ecchi"]), "Mature 17+", "ecchi");
Expect(ComicMetadata.AgeRating(["Action", "Comedy"]), "", "no age limit");
Expect(ComicMetadata.AgeRating(null), "", "no genres");
Expect(ComicMetadata.AgeRating(["ADULT"]), "Adults Only 18+", "case");
Expect(ComicMetadata.MangaFlag("Manga", []), "YesAndRightToLeft", "manga reads right to left");
Expect(ComicMetadata.MangaFlag("Manhwa", []), "Yes", "manhwa");
Expect(ComicMetadata.MangaFlag("Manhua", []), "Yes", "manhua");
Expect(ComicMetadata.MangaFlag("Comic", ["manga"]), "", "a comic stays a comic");
Expect(ComicMetadata.MangaFlag(null, ["Manga"]), "YesAndRightToLeft", "no type, manga genre");
Expect(ComicMetadata.MangaFlag(null, []), "", "nothing known");
Expect(ComicMetadata.Summary("<p>Hello &amp; <b>bye</b></p>"), "Hello & bye", "html summary");
Expect(ComicMetadata.Summary("  "), "", "blank summary");
Expect(ComicMetadata.Summary(new string('x', 5000)).Length.ToString(), "4000", "long summary is cut");
// split against whole numbering
void Form(decimal n, decimal[] held, bool want, string label, bool frac = false) => Expect(ChapterFilter.IsHeldInAnotherForm(n, new HashSet<decimal>(held), frac).ToString(), want.ToString(), label);
Form(1.1m, [1], true, "part of a chapter you have whole");
Form(95.1m, [95], true, "new part of your last chapter");
Form(1.2m, [1.1m], false, "second part after the first");
Form(2.1m, [1], false, "part of a chapter you lack");
Form(1, [1.1m, 1.2m], true, "whole chapter you have split");
Form(10, [10.5m], false, "an extra does not stand for its chapter");
Form(10, [10.1m], false, "one part only is not the whole chapter");
Form(10.5m, [10], false, "extras allowed by setting", true);
Form(0, [], false, "nothing held");

// one chapter, one file across sources
Guid me = Guid.NewGuid(), other = Guid.NewGuid();
void Else(Guid source, decimal? n, string? file, bool deleted, bool want, string label) => Expect(ChapterFilter.HeldElsewhere([(source, n, file, deleted)], me, 5).ToString(), want.ToString(), label);
Else(other, 5, "a.cbz", false, true, "other source has it");
Else(me, 5, "a.cbz", false, false, "my own copy does not count");
Else(other, 6, "a.cbz", false, false, "different chapter");
Else(other, 5, "", false, false, "listed but not downloaded");
Else(other, 5, null, false, false, "no file");
Else(other, 5, "a.cbz", true, false, "deleted copy");
Else(other, null, "a.cbz", false, false, "no number");

Console.WriteLine(bad == 0 ? "parser ok" : $"{bad} failed"); return bad;
