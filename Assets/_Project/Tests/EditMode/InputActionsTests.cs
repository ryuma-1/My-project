using System.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Game.Tests
{
    public sealed class InputActionsTests
    {
        private static InputActionMap PlayerMap => InputSystem.actions.FindActionMap("Player", throwIfNotFound: true);

        [Test]
        public void PlayerマップはMoveInteractCancelMenuの4つだけを持つ()
        {
            string[] names = PlayerMap.actions.Select(a => a.name).ToArray();
            Assert.That(names, Is.EqualTo(new[] { "Move", "Interact", "Cancel", "Menu" }));
        }

        [TestCase("Move")]
        [TestCase("Interact")]
        [TestCase("Cancel")]
        [TestCase("Menu")]
        public void 各アクションはキーボードとゲームパッドの両方に割り当てられている(string actionName)
        {
            string[] paths = PlayerMap.FindAction(actionName, throwIfNotFound: true)
                .bindings.Where(b => !b.isComposite).Select(b => b.path).ToArray();
            Assert.That(paths, Has.Some.StartsWith("<Keyboard>"));
            Assert.That(paths, Has.Some.StartsWith("<Gamepad>"));
        }
    }
}
