using System.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Game.Tests
{
    public sealed class InputActionsTests
    {
        private static InputActionMap PlayerMap => InputSystem.actions.FindActionMap("Player", throwIfNotFound: true);

        /// <summary>Player マップは Move、Interact、Cancel、Menu の4つのアクションだけを、この順に持つ。</summary>
        [Test]
        public void PlayerMap_HasOnlyMoveInteractCancelMenu()
        {
            string[] names = PlayerMap.actions.Select(a => a.name).ToArray();
            Assert.That(names, Is.EqualTo(new[] { "Move", "Interact", "Cancel", "Menu" }));
        }

        /// <summary>Player マップの各アクションは、キーボードのキーに割り当てられている。</summary>
        /// <param name="actionName">確かめるアクションの名前。</param>
        [TestCase("Move")]
        [TestCase("Interact")]
        [TestCase("Cancel")]
        [TestCase("Menu")]
        public void PlayerAction_HasKeyboardBinding(string actionName)
        {
            Assert.That(BindingPaths(actionName), Has.Some.StartsWith("<Keyboard>"));
        }

        /// <summary>Player マップの各アクションは、ゲームパッドのボタンやスティックに割り当てられている。</summary>
        /// <param name="actionName">確かめるアクションの名前。</param>
        [TestCase("Move")]
        [TestCase("Interact")]
        [TestCase("Cancel")]
        [TestCase("Menu")]
        public void PlayerAction_HasGamepadBinding(string actionName)
        {
            Assert.That(BindingPaths(actionName), Has.Some.StartsWith("<Gamepad>"));
        }

        private static string[] BindingPaths(string actionName)
        {
            return PlayerMap.FindAction(actionName, throwIfNotFound: true)
                .bindings.Where(b => !b.isComposite).Select(b => b.path).ToArray();
        }
    }
}
