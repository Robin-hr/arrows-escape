using System.Linq;
using ArrowEscape.Core;
using ArrowEscape.UI;
using ArrowEscape.View;
using NUnit.Framework;
using UnityEngine;
namespace ArrowEscape.Tests
{
    /// <summary>Step 18: board card, navy deep boards, clean HUD cards and the level-complete layout.</summary>
    public sealed class Step18Tests
    {
        [Test] public void BoardCardFramesTheShapeAndFollowsTheBoardColour()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                scene.Bootstrap.ShowLevel(0);
                var dots = scene.Board.GetComponent<PaperDots>(); dots.Refresh(true);
                Assert.That(dots.Card, Is.Not.Null); Assert.That(dots.Card.enabled, Is.True);
                Bounds content = scene.Board.ContentBounds;
                Assert.That(dots.Card.size.x, Is.EqualTo(content.size.x + PaperDots.CardMargin * 2).Within(.001f));
                Assert.That(dots.Card.size.y, Is.EqualTo(content.size.y + PaperDots.CardMargin * 2).Within(.001f));
                Assert.That(dots.Card.color, Is.EqualTo(PaperDots.CardColor(scene.Board.Backdrop, true)));
                Assert.That(SkinBackdrop.Luminance(dots.Card.color), Is.GreaterThan(SkinBackdrop.Luminance(scene.Board.Backdrop)), "the card is lighter than the paper around it");
                // The dots stay inside the card instead of covering the whole screen.
                Assert.That(dots.Renderer.bounds.size.x, Is.LessThan(dots.Card.size.x)); Assert.That(dots.Renderer.bounds.size.y, Is.LessThan(dots.Card.size.y));
                // Equipping a glowing style while the board is hidden still recolours the card when it comes back.
                scene.Board.SetVisible(false);
                scene.Bootstrap.Inventory.Shop.AddCoins(2000); scene.Bootstrap.Inventory.TryBuy("inferno_streak"); scene.Bootstrap.Inventory.TryEquip("inferno_streak");
                scene.Board.SetVisible(true); dots.Refresh(false);
                Assert.That(scene.Board.IsLightBoard, Is.True, "Step 20: white boards by day");
                Assert.That(dots.Card.color, Is.EqualTo(PaperDots.CardColor(scene.Board.Backdrop, true)));
            }
        }

        [Test] public void DeepBoardsStayInTheNavyFamily()
        {
            foreach (var skin in ArrowSkinRegistry.All)
            {
                if (SkinBackdrop.LightBoard(skin.Id, false)) continue;
                for (int key = 0; key < 8; key++)
                {
                    Color c = SkinBackdrop.For(skin.Id, key, false);
                    Color.RGBToHSV(c, out float h, out float s, out _);
                    Assert.That(c.b, Is.GreaterThan(c.g), skin.Id + ": blue leads, never olive or brown");
                    Assert.That(h * 360f, Is.InRange(195f, 310f), skin.Id + " hue");
                    Assert.That(s, Is.GreaterThan(.4f), skin.Id + ": rich, not grey");
                }
            }
        }

        [Test] public void HudCardsBlockTheBoardAndCountsSitOnTheTileCorner()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                scene.Flow.MainMenu.PlayButton.onClick.Invoke(); scene.Bootstrap.ShowLevel(1);
                var hud = scene.Hud.Hud; Canvas.ForceUpdateCanvases();
                foreach (var card in new[] { hud.TopCard, hud.BottomCard })
                {
                    Vector2 corner = RectTransformUtility.WorldToScreenPoint(null, card.TransformPoint(new Vector3(card.rect.xMin + 30, card.rect.center.y)));
                    Assert.That(scene.Hud.IsBlocked(corner), Is.True, card.parent.name + " blocks taps under it");
                }
                var badge = (RectTransform)hud.HintCountText.transform.parent;
                Assert.That(badge.anchorMin, Is.EqualTo(new Vector2(1, 1)), "the count badge sits on the tile's top-right corner, clear of the caption");
                Assert.That(hud.HintButton.transform.Find("HintCaption"), Is.Not.Null, "captions live inside their tiles");
                hud.SetProgress(.5f); Assert.That(hud.ProgressFill.rectTransform.anchorMax.x, Is.EqualTo(.5f).Within(.001f), "progress fills across the top card");
            }
        }

        [Test] public void LevelCompleteHasOneWidePrimaryAction()
        {
            using (var scene = new EconomyTestScene(withUi: true))
            {
                var panel = scene.Hud.CompletePanel;
                var next = (RectTransform)panel.NextButton.transform;
                Assert.That(next.sizeDelta.x, Is.GreaterThan(600), "NEXT LEVEL fits on one line");
                var row = new[] { panel.ReplayButton, panel.LevelsButton, panel.HomeButton }.Select(b => ((RectTransform)b.transform).anchoredPosition.y).Distinct().ToArray();
                Assert.That(row.Length, Is.EqualTo(1), "secondary actions share one row");
                Assert.That(row[0], Is.LessThan(next.anchoredPosition.y));
            }
        }
    }
}
