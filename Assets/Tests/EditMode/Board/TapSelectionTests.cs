using Game.Core.Board;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    public sealed class TapSelectionTests
    {
        [Test]
        public void Tap_NothingSelected_SelectsTheGem()
        {
            var selection = new TapSelection();

            var result = selection.Tap(new GridPosition(3, 3));

            Assert.That(result.Kind, Is.EqualTo(TapResultKind.Selected));
            Assert.That(selection.HasSelection, Is.True);
            Assert.That(selection.Selected, Is.EqualTo(new GridPosition(3, 3)));
        }

        [Test]
        public void Tap_TheSelectedGemAgain_Deselects()
        {
            var selection = new TapSelection();
            selection.Tap(new GridPosition(3, 3));

            var result = selection.Tap(new GridPosition(3, 3));

            Assert.That(result.Kind, Is.EqualTo(TapResultKind.Deselected));
            Assert.That(selection.HasSelection, Is.False);
        }

        [TestCase(4, 3)]
        [TestCase(2, 3)]
        [TestCase(3, 4)]
        [TestCase(3, 2)]
        public void Tap_ANeighbour_AsksForASwapAndClearsTheSelection(int x, int y)
        {
            var selection = new TapSelection();
            selection.Tap(new GridPosition(3, 3));

            var result = selection.Tap(new GridPosition(x, y));

            Assert.That(result.Kind, Is.EqualTo(TapResultKind.Swap));
            Assert.That(result.First, Is.EqualTo(new GridPosition(3, 3)));
            Assert.That(result.Second, Is.EqualTo(new GridPosition(x, y)));
            Assert.That(selection.HasSelection, Is.False);
        }

        [TestCase(4, 4)]
        [TestCase(5, 3)]
        [TestCase(0, 0)]
        public void Tap_AGemThatIsNotANeighbour_SelectsThatGemInstead(int x, int y)
        {
            var selection = new TapSelection();
            selection.Tap(new GridPosition(3, 3));

            var result = selection.Tap(new GridPosition(x, y));

            Assert.That(result.Kind, Is.EqualTo(TapResultKind.Selected), "diagonal or farther gems cannot be swapped");
            Assert.That(selection.Selected, Is.EqualTo(new GridPosition(x, y)));
        }

        [Test]
        public void Clear_Selected_NothingIsSelectedAndTheNextTapSelects()
        {
            var selection = new TapSelection();
            selection.Tap(new GridPosition(3, 3));

            selection.Clear();
            var result = selection.Tap(new GridPosition(4, 3));

            Assert.That(result.Kind, Is.EqualTo(TapResultKind.Selected), "after clearing, a neighbour is just selected, not swapped");
        }
    }
}
