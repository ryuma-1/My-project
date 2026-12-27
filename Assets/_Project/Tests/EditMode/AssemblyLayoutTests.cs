using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace Game.Tests
{
    public sealed class AssemblyLayoutTests
    {
        private static readonly string[] RuntimeAssemblyNames = { "Game.Core", "Game.Title", "Game.Field" };

        private static readonly string[] ScreenAssemblyNames = { "Game.Title", "Game.Field" };

        /// <summary>規約どおりの名前の asmdef がある。</summary>
        /// <param name="assemblyName">あるはずのアセンブリの名前。</param>
        [TestCaseSource(nameof(RuntimeAssemblyNames))]
        public void RuntimeAssembly_HasAsmdef(string assemblyName)
        {
            Assert.That(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assemblyName), Is.Not.Null, $"{assemblyName} の asmdef がない");
        }

        /// <summary>画面のアセンブリが参照する Game のアセンブリは、Game.Core と Game.Models だけである。</summary>
        /// <param name="assemblyName">確かめる画面のアセンブリの名前。</param>
        [TestCaseSource(nameof(ScreenAssemblyNames))]
        public void ScreenAssembly_ReferencesOnlyCoreAndModels(string assemblyName)
        {
            string[] gameReferences = GameReferencesOf(assemblyName);

            Assert.That(gameReferences, Is.SubsetOf(new[] { "Game.Core", "Game.Models" }));
        }

        /// <summary>Game.Core が参照してよい Game のアセンブリは、Game.Models だけである。</summary>
        [Test]
        public void CoreAssembly_ReferencesOnlyModels()
        {
            string[] gameReferences = GameReferencesOf("Game.Core");

            Assert.That(gameReferences, Is.SubsetOf(new[] { "Game.Models" }));
        }

        /// <summary>コンパイルされたアセンブリの参照のうち、名前が Game. で始まるものを返す。</summary>
        /// <param name="assemblyName">参照を調べるアセンブリの名前。</param>
        /// <returns>参照しているアセンブリの名前。</returns>
        private static string[] GameReferencesOf(string assemblyName)
        {
            return CompilationPipeline.GetAssemblies()
                .Single(a => a.name == assemblyName)
                .assemblyReferences
                .Select(a => a.name)
                .Where(name => name.StartsWith("Game."))
                .ToArray();
        }
    }
}
