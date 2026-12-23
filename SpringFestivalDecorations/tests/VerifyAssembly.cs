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
                Check(types.Count(t=>t.BaseType!=null && (t.BaseType.Name=="IBuildingConfig" || t.BaseType.Name=="FestivalPapercutConfig") && !t.IsAbstract && t.IsPublic)==10,"Building classes");
                Check(types.Count(t=>t.BaseType!=null && t.BaseType.FullName=="KMod.UserMod2" && t.IsPublic)==1,"Mod entry point");
                var paper = types.Single(t=>t.Name=="Papercut");
                Check(paper.BaseType.Name=="Artable", "Independent paper artwork");
                Check(!mod.GetTypeReferences().Any(t=>t.Name=="Painting" || t.Name=="Sculpture"),
                    "Unexpected dependency on a concrete art class");
                var setup = paper.Methods.Single(m=>m.Name=="Attach");
                Check(setup.Body.Instructions.Any(i=>i.Operand is MethodReference &&
                    ((MethodReference)i.Operand).Name=="SetWorkTime" && Equals(i.Previous.Operand,40f)),
                    "Initialize total and remaining work together");
                Check(setup.Body.Instructions.Any(i=>i.Operand is FieldReference &&
                    ((FieldReference)i.Operand).Name=="artWorkTime" && Equals(i.Previous.Operand,40f)),
                    "Window paper base work time");
                var anim = paper.Methods.Single(m=>m.Name=="GetAnim").Body.Instructions;
                Check(anim.Any(i=>i.Operand as string=="paint") &&
                    anim.Any(i=>i.Operand is MethodReference &&
                        ((MethodReference)i.Operand).DeclaringType.FullName=="MultitoolController/Instance" &&
                        i.Previous.OpCode==Mono.Cecil.Cil.OpCodes.Ldnull), "Paint action without splash");
                var cut = types.Single(t=>t.Name=="GrubgrubPapercutConfig");
                var dlc = cut.Methods.Single(m=>m.Name=="GetRequiredDlcIds");
                Check(dlc.Body.Instructions.Any(i=>i.Operand is MemberReference &&
                    ((MemberReference)i.Operand).DeclaringType.Name=="DlcManager" &&
                    ((MemberReference)i.Operand).Name.Contains("EXPANSION1")), "Grubgrub DLC requirement");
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
                        var candidates=owner.Methods.Where(m=>m.Name==name);
                        if (att.ConstructorArguments.Count==4) {
                            var signature=(CustomAttributeArgument[])att.ConstructorArguments[2].Value;
                            var modes=(CustomAttributeArgument[])att.ConstructorArguments[3].Value;
                            var names=signature.Select((a,i)=>((TypeReference)a.Value).FullName+
                                (Convert.ToInt32(modes[i].Value)==0?"":"&"));
                            candidates=candidates.Where(m=>m.Parameters.Select(p=>p.ParameterType.FullName).SequenceEqual(names));
                        }
                        var original=candidates.Single();
                        var callback=t.Methods.Single(m=>m.Name=="Prefix" || m.Name=="Postfix");
                        foreach(var p in callback.Parameters) {
                            var expected=p.Name=="__instance" ? owner.FullName : p.Name=="__result" ? original.ReturnType.FullName :
                                original.Parameters[int.Parse(p.Name.Substring(2))].ParameterType.FullName;
                            Check(expected.TrimEnd('&')==p.ParameterType.FullName, "Patch parameter "+p.Name);
                        }
                        Console.WriteLine("OK "+owner.Name+"."+name+" -> "+t.Name);
                        patches++;
                    }
                }
                Check(calls>0 && patches==5,"Missing dependencies or patches");
                Console.WriteLine("PASS: 2 papers + 8 legacy buildings, "+calls+" member references, "+patches+" patch targets");
            }
        }
    }
}

