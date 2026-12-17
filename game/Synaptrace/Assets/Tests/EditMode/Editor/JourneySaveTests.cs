using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Synaptrace.EditorTools.Tests
{
    public sealed class JourneySaveTests
    {
        private string directory;
        private static Type Type(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        [SetUp] public void Setup() { directory = Path.Combine(Path.GetTempPath(),"synaptrace-save-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory); }
        [TearDown] public void Cleanup() { if (Directory.Exists(directory)) Directory.Delete(directory,true); }

        [Test]
        public void DamagedPrimarySaveRestoresLastAtomicBackup()
        {
            string path = Path.Combine(directory,"journey.json");
            var store = Type("Synaptrace.World.JourneySaveStore");
            var dataType = Type("Synaptrace.World.JourneySave");
            object data = Activator.CreateInstance(dataType);
            dataType.GetField("checkpointId").SetValue(data,"transit-hub");
            Assert.That(store.GetMethod("Write").Invoke(null,new[] {path,data}),Is.EqualTo(true));
            dataType.GetField("checkpointId").SetValue(data,"neural-facility");
            Assert.That(store.GetMethod("Write").Invoke(null,new[] {path,data}),Is.EqualTo(true));
            File.WriteAllText(path,"{}");
            object[] args = {path,null};
            Assert.That(store.GetMethod("TryRead").Invoke(null,args),Is.EqualTo(true));
            Assert.That(dataType.GetField("checkpointId").GetValue(args[1]),Is.EqualTo("transit-hub"));
        }

        [Test]
        public void UnsupportedSaveVersionIsRejectedWithoutChangingFile()
        {
            string path = Path.Combine(directory,"journey.json");
            const string content = "{\"version\":99,\"checkpointId\":\"transit-hub\",\"discovered\":[],\"checkpoints\":[],\"relays\":[],\"fragments\":[]}";
            File.WriteAllText(path,content);
            object[] args = {path,null};
            Assert.That(Type("Synaptrace.World.JourneySaveStore").GetMethod("TryRead").Invoke(null,args),Is.EqualTo(false));
            Assert.That(File.ReadAllText(path),Is.EqualTo(content));
        }
    }
}
