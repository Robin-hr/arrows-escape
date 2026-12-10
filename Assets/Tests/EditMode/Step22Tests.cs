using System.Linq;
using ArrowEscape.Core;
using ArrowEscape.View;
using NUnit.Framework;
using UnityEngine;
namespace ArrowEscape.Tests
{
    /// <summary>Step 22: every arrow keeps one shape (triangle head, solid body, box tail) on the day and the night board.</summary>
    public sealed class Step22Tests
    {
        private static readonly string[] ids = new[] { "classic" }.Concat(ArrowSkinRegistry.All.Select(s => s.Id)).ToArray();
        private static readonly string[] effectRenderers = { "Patterned body", "Soft halo", "Elemental SDF head", "Inferno SDF flame head", "Reference head", "Reference tail" };

        [TestCaseSource(nameof(ids))] public void SameArrowShapeByDayAndNight(string id)
        {
            using (var s = new EconomyTestScene())
            {
                var board = new Board(8, 8);
                board.TryAddArrow(new Arrow(1, new[] { new Cell(1, 1), new Cell(2, 1), new Cell(3, 1), new Cell(3, 2) }, Direction.Up), out _);
                board.TryAddArrow(2, 6, 6, Direction.Left, out _);
                s.Game.StartLevel(board);
                foreach (bool night in new[] { false, true })
                {
                    s.Board.NightMode = night; s.Board.SetArrowSkin(id);
                    Assert.That(s.Board.TryGetArrowView(1, out ArrowView view), Is.True);
                    var path = view.Path;
                    // The tail always finishes in the box, drawn with its own texture (a shared material drew heads as boxes).
                    Assert.That(path.TailArt.enabled, Is.True, id + " night=" + night + ": box tail");
                    Assert.That(path.TailArt.sharedMaterial.mainTexture, Is.SameAs(path.TailArt.sprite.texture), id + ": tail material owns its texture");
                    SpriteRenderer head;
                    if (id == "classic") head = path.HeadArt;
                    else
                    {
                        Assert.That(view.Skin.Flat, Is.True, id + " night=" + night + ": solid arrow");
                        Assert.That(path.HeadArt.enabled, Is.False);
                        head = view.Skin.UniformHead; Assert.That(head.sprite, Is.SameAs(ArrowCaps.Head(id)), id + ": its own triangle head");
                        foreach (var r in view.GetComponentsInChildren<Renderer>())
                            if (effectRenderers.Contains(r.name)) Assert.That(r.enabled, Is.False, id + " night=" + night + " " + r.name);
                        Color face = SkinBackdrop.ArrowFace(id, !night);
                        Assert.That(view.BaseColor, Is.EqualTo(face), id + ": ribbon wears the face colour");
                        Assert.That(SkinBackdrop.Contrast(face, SkinBackdrop.For(id, 0, !night)), Is.GreaterThanOrEqualTo(4.5f), id + " night=" + night + ": readable");
                    }
                    Assert.That(head.enabled, Is.True, id + " night=" + night + ": triangle head");
                    Assert.That(head.sharedMaterial.mainTexture, Is.SameAs(head.sprite.texture), id + ": head material owns its texture");
                    Assert.That(s.Board.TryGetArrowView(2, out ArrowView single), Is.True);
                    if (id != "classic") Assert.That(single.SpriteRenderer.enabled, Is.True, id + ": one-cell arrows keep the arrow sprite");
                }
            }
        }
    }
}
