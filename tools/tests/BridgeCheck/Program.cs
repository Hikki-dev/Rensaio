// The extension converter must repair constructors R8 strips from extension classes (run: dotnet run).
using Microsoft.Extensions.Logging.Abstractions;
using Mihon.ExtensionsBridge.Core.Services;
using Mihon.ExtensionsBridge.Models;
using org.objectweb.asm;
using org.objectweb.asm.tree;

int bad = 0;
void Expect(bool ok, string what) { if (!ok) { bad++; Console.WriteLine("FAIL " + what); } }

ClassNode Class(string name, string super, params (string desc, string callsOwner)[] ctors)
{
    var cn = new ClassNode { name = name, superName = super, version = Opcodes.V1_8, access = Opcodes.ACC_PUBLIC };
    foreach (var (desc, owner) in ctors)
    {
        var m = new MethodNode(Opcodes.ACC_PUBLIC, "<init>", desc, null, null) { maxStack = 2, maxLocals = 2 };
        m.instructions.add(new VarInsnNode(Opcodes.ALOAD, 0));
        if (desc != "()V") m.instructions.add(new VarInsnNode(Opcodes.ILOAD, 1));
        m.instructions.add(new MethodInsnNode(Opcodes.INVOKESPECIAL, owner, "<init>", desc, false));
        m.instructions.add(new InsnNode(Opcodes.RETURN));
        cn.methods.add(m);
    }
    return cn;
}
bool Has(ClassNode cn, string desc) => Enumerable.Range(0, cn.methods.size()).Select(i => (MethodNode)cn.methods.get(i)).Any(m => m.name == "<init>" && m.desc == desc);
int Ctors(ClassNode cn) => Enumerable.Range(0, cn.methods.size()).Count(i => ((MethodNode)cn.methods.get(i)).name == "<init>");
void Correct(params ClassNode[] classes) => new DexNewInstanceCorrector(new DexNewInstanceOracle(), NullLogger.Instance).CorrectAll(classes);

// The MangaBuddy 1.6 crash: parent with no constructor at all.
var parent = Class("y4", "java/lang/Object");
var child = Class("c", "y4", ("()V", "y4"));
Correct(parent, child);
Expect(Has(parent, "()V"), "missing parent constructor is added");

// Two levels stripped: both get one.
var top = Class("top", "java/lang/Object"); var mid = Class("mid", "top"); var low = Class("low", "mid", ("()V", "mid"));
Correct(top, mid, low);
Expect(Has(top, "()V") && Has(mid, "()V"), "whole constructor chain is added");

// An existing constructor is not duplicated.
var has = Class("has", "java/lang/Object", ("()V", "java/lang/Object"));
Correct(has, Class("sub", "has", ("()V", "has")));
Expect(Ctors(has) == 1, "existing constructor is left alone");

// Object has no (int) constructor: do not write one that would call it.
var intParent = Class("p", "java/lang/Object");
Correct(intParent, Class("s", "p", ("(I)V", "p")));
Expect(Ctors(intParent) == 0, "no impossible constructor");

// Parent from a library (outside the jar) is left to the library.
var lib = Class("x", "java/util/ArrayList", ("()V", "java/util/ArrayList"));
Correct(lib);
Expect(Ctors(lib) == 1, "library parent untouched");

// The version and auto-update you pick on a copy must reach the stored record.
RepositoryGroup Group(int active, bool auto) => new() { Name = "g", ActiveEntry = active, AutoUpdate = auto, Entries = [new(), new()] };
var stored = Group(0, false);
ExtensionManager.ApplyChoice(stored, Group(1, true));
Expect(stored.ActiveEntry == 1 && stored.AutoUpdate, "chosen version and auto-update are kept");
try { ExtensionManager.ApplyChoice(stored, Group(5, true)); Expect(false, "bad index refused"); } catch (InvalidOperationException) { }
Expect(stored.ActiveEntry == 1, "a refused choice changes nothing");

Console.WriteLine(bad == 0 ? "bridge ok" : $"{bad} failed");
return bad;
