using System;
using System.IO;
using System.Linq;
using Mono.Cecil;

// Resolve every compiled call against the caller's reference assemblies.
// Read metadata only. No Unity game code is loaded or invoked here.
static class VerifyAssembly {
    static void Check(bool result,string message) {
        if(!result)throw new Exception(message);
    }
    static void Main(string[] args) {
        using(var resolver=new DefaultAssemblyResolver()) {
            resolver.AddSearchDirectory(Path.GetFullPath(args[1]));
            resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
            var parameters=new ReaderParameters {AssemblyResolver=resolver};
            using(var lib=AssemblyDefinition.ReadAssembly(args[0],parameters)) {
                var mod=lib.MainModule;
                Check(lib.Name.Name=="ChineseNewYear","Assembly name");
                var types=mod.GetTypes().ToArray();
                Check(types.Count(t=>t.BaseType!=null && t.BaseType.Name=="IBuildingConfig" && t.IsPublic)==6,"Building classes");
                Check(types.Count(t=>t.BaseType!=null && t.BaseType.FullName=="KMod.UserMod2" && t.IsPublic)==1,"Mod entry point");
                int calls=0, patches=0;
                foreach(var r in mod.GetMemberReferences()) {
                    var definition=r.Resolve();
                    Check(definition!=null, "Unresolved "+r);
                    calls++;
                }
                foreach(var t in types) {
                    foreach(var att in t.CustomAttributes.Where(a=>a.AttributeType.FullName=="HarmonyLib.HarmonyPatch")) {
                        var owner=((TypeReference)att.ConstructorArguments[0].Value).Resolve();
                        var name=(string)att.ConstructorArguments[1].Value;
                        var original=owner.Methods.Single(m=>m.Name==name);
                        var callback=t.Methods.Single(m=>m.Name=="Prefix" || m.Name=="Postfix");
                        foreach(var p in callback.Parameters) {
                            var expected=p.Name=="__instance" ? owner.FullName :
                                original.Parameters[int.Parse(p.Name.Substring(2))].ParameterType.FullName;
                            Check(expected==p.ParameterType.FullName, "Patch parameter "+p.Name);
                        }
                        Console.WriteLine("OK "+owner.Name+"."+name+" -> "+t.Name);
                        patches++;
                    }
                }
                Check(calls>100 && patches==5,"Missing dependencies or patches");
                Console.WriteLine("PASS: 6 buildings, "+calls+" member references, "+patches+" patch targets");
            }
        }
    }
}
