using System;
using ArrowEscape.Core;
using ArrowEscape.Data;
using ArrowEscape.View;
using UnityEngine;
namespace ArrowEscape.UI
{
    /// <summary>One detail sheet reused across all items; confirmation is a separate modal.</summary>
    public sealed class ShopDetailSheet : MonoBehaviour
    {
        private InventoryService inventory;
        private ConfirmDialog confirm;
        private GameController game;
        private LiveSkinPreview live;
        private LiveThemePreview themePreview;
        private UnityEngine.UI.Button flyButton,darkButton;
        private UnityEngine.UI.Text previewNote,signature;
        private UnityEngine.UI.AspectRatioFitter previewAspect;
        private AvatarBadge badge;
        /// <summary>Whether the selected item is an avatar or frame shown as static portrait art.</summary>
        public bool HasStaticPreview=>badge!=null&&badge.gameObject.activeSelf||Item!=null&&(Item.Slot==ShopSlot.Sound||ShopCard.DesignCard(Item.Id)!=null);
        /// <summary>Plays the tap sound's sample melody (sound items only).</summary>
        public UnityEngine.UI.Button SampleButton { get; private set; }
        /// <summary>Whether the selected item uses the live skin board.</summary>
        public bool HasLivePreview=>live!=null&&live.gameObject.activeSelf||themePreview!=null&&themePreview.gameObject.activeSelf;
        private UnityEngine.UI.Text nameText,category,description,mainLabel;
        /// <summary>Full-screen blocking root.</summary>
        public RectTransform Root { get; private set; }
        /// <summary>Whether a detail sheet is open.</summary>
        public bool IsVisible=>Root!=null&&Root.gameObject.activeSelf;
        /// <summary>The selected item.</summary>
        public ShopItem Item { get; private set; }
        /// <summary>Large cached preview.</summary>
        public UnityEngine.UI.RawImage Preview { get; private set; }
        /// <summary>The single purchase/equip action.</summary>
        public UnityEngine.UI.Button MainButton { get; private set; }
        /// <summary>Back action closes only the sheet.</summary>
        public UnityEngine.UI.Button BackButton { get; private set; }
        /// <summary>Observable button label for tests.</summary>
        public string ActionText=>mainLabel.text;
        /// <summary>Raised after a successful purchase or equipment change.</summary>
        public event Action Changed;
        /// <summary>Creates the initially hidden detail sheet.</summary>
        public void Build(Transform parent,ConfirmDialog dialog,GameController controller)
        {
            confirm=dialog;game=controller;
            Root=UiFactory.ScreenRoot("ShopDetail",parent,ViewTheme.PanelDim,out var safe);
            var card=UiFactory.Column(safe,900,1300);var surface=card.gameObject.AddComponent<UnityEngine.UI.Image>();NeonKit.Panel(surface,NeonKit.Cyan);
            BackButton=UiFactory.Button("",card,new Vector2(-340,550));((RectTransform)BackButton.transform).sizeDelta=new Vector2(112,112);UiStyle.Icon("Back",BackButton.transform,UiSpriteShape.Back,Vector2.zero,48,Color.white);BackButton.onClick.AddListener(Hide);
            nameText=BrandArt.Text("Name",card,"",50,new Vector2(640,110),new Vector2(40,425),Color.white);nameText.horizontalOverflow=HorizontalWrapMode.Wrap;nameText.resizeTextForBestFit=true;nameText.resizeTextMinSize=28;nameText.resizeTextMaxSize=50;
            category=UiFactory.Text("Category",card,"",UiStyle.Body,new Vector2(820,64),new Vector2(0,330));category.color=UiStyle.Muted;
            badge=AvatarBadge.Create("PortraitPreview",card,400,new Vector2(0,110));badge.gameObject.SetActive(false);
            Preview=UiFactory.Rect("LargePreview",card,new Vector2(780,340),new Vector2(0,110)).gameObject.AddComponent<UnityEngine.UI.RawImage>();Preview.raycastTarget=false;previewAspect=Preview.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();previewAspect.aspectMode=UnityEngine.UI.AspectRatioFitter.AspectMode.HeightControlsWidth;
            description=UiFactory.Text("Description",card,"",UiStyle.Body,new Vector2(780,125),new Vector2(0,-140));
            signature=UiFactory.Text("Signature",card,"",UiStyle.Caption,new Vector2(780,100),new Vector2(0,-240));signature.fontStyle=FontStyle.Italic;
            previewNote=UiFactory.Text("PreviewNote",card,"Color preview - full effects coming later",UiStyle.Caption,new Vector2(780,70),new Vector2(0,-315));previewNote.color=UiStyle.Muted;
            flyButton=UiFactory.Button("Watch it fly",card,new Vector2(-185,-310));darkButton=UiFactory.Button("Light / Dark",card,new Vector2(210,-310));
            ((RectTransform)flyButton.transform).sizeDelta=new Vector2(340,85);((RectTransform)darkButton.transform).sizeDelta=new Vector2(340,85);
            flyButton.onClick.AddListener(FlyPreview);darkButton.onClick.AddListener(TogglePreviewDark);
            SampleButton=UiFactory.Button("PLAY SAMPLE",card,new Vector2(0,-310));((RectTransform)SampleButton.transform).sizeDelta=new Vector2(460,90);NeonKit.WithIcon(SampleButton,"icon_play",54);
            SampleButton.onClick.AddListener(PlaySample);SampleButton.gameObject.SetActive(false);
            var liveGo=new GameObject("Live shop preview");liveGo.transform.SetParent(transform,false);live=liveGo.AddComponent<LiveSkinPreview>();live.Initialize(controller==null?null:controller.GetComponent<AudioDirector>());liveGo.SetActive(false);
            var themeGo=new GameObject("Live theme detail");themeGo.transform.SetParent(transform,false);themePreview=themeGo.AddComponent<LiveThemePreview>();themePreview.Initialize(new Vector2(39000,39000),640,360);themeGo.SetActive(false);
            MainButton=UiFactory.Button("",card,new Vector2(0,-475),NeonButtonStyle.Primary);((RectTransform)MainButton.transform).sizeDelta=new Vector2(700,128);mainLabel=MainButton.GetComponentInChildren<UnityEngine.UI.Text>();MainButton.onClick.AddListener(OnMain);Hide();
        }
        /// <summary>Shows catalog text; preview rendering remains lazy.</summary>
        public void Show(ShopItem item,InventoryService service)
        {Item=item;inventory=service;nameText.text=item.Name;category.text=item.Category;description.text=item.Description;signature.text=ArrowSkinRegistry.Find(item.Id)?.Signature??"";Preview.texture=null;bool implemented=ArrowSkinRegistry.Find(item.Id)!=null;previewAspect.aspectRatio=implemented?640f/360:1;flyButton.gameObject.SetActive(implemented);darkButton.gameObject.SetActive(implemented);previewNote.gameObject.SetActive(!implemented);
            var design=ShopCard.DesignCard(item.Id);
            if(design!=null){implemented=false;flyButton.gameObject.SetActive(false);darkButton.gameObject.SetActive(false);previewNote.gameObject.SetActive(false);previewAspect.aspectRatio=640f/360;}
            live.gameObject.SetActive(implemented);if(implemented){if(ArrowSkinRegistry.Find(item.Id)?.PrefersDarkBoard==true)live.SetDark(true);live.Show(item.Id);Preview.texture=live.Texture;}
            if(design!=null)Preview.texture=design;
            bool themed=ThemeDesign.Index(item.Id)>=0;themePreview.gameObject.SetActive(themed);if(themed){themePreview.Show(item.Id);themePreview.ShowSample(service.State.EquippedArrowId);Preview.texture=themePreview.Texture;previewAspect.aspectRatio=640f/360;previewNote.gameObject.SetActive(false);}
            category.color=UiStyle.Category(item.Category);
            bool portrait=item.Slot==ShopSlot.Avatar||item.Slot==ShopSlot.Frame;badge.gameObject.SetActive(portrait);Preview.enabled=!portrait;
            bool sound=item.Slot==ShopSlot.Sound;SampleButton.gameObject.SetActive(sound);
            if(sound){previewNote.gameObject.SetActive(false);Preview.texture=BrandArt.Texture("Icons3D/i3_sound");previewAspect.aspectRatio=1;PlaySample();}
            if(portrait){previewNote.gameObject.SetActive(false);badge.Set(item.Slot==ShopSlot.Avatar?item.Id:service.State.EquippedAvatarId,item.Slot==ShopSlot.Frame?item.Id:service.State.EquippedFrameId);}
            Root.gameObject.SetActive(true);Root.SetAsLastSibling();Refresh();}
        /// <summary>Reflects exact ownership and affordability state.</summary>
        public void Refresh()
        {
            if(Item==null||inventory==null)return;var shop=inventory.Shop;
            string label=!Item.IsAvailable?"Coming soon":shop.IsEquipped(Item.Id)?"Equipped":shop.IsOwned(Item.Id)?"Equip":shop.CanAfford(shop.PriceOf(Item))?"Buy - "+shop.PriceOf(Item):"Need "+(shop.PriceOf(Item)-inventory.State.Coins)+" more";
            mainLabel.text=label;MainButton.interactable=Item.IsAvailable&&!shop.IsEquipped(Item.Id)&&(shop.IsOwned(Item.Id)||shop.CanAfford(shop.PriceOf(Item)));
        }
        private void OnMain()
        {
            if(!MainButton.interactable||Item==null)return;
            if(inventory.Shop.IsOwned(Item.Id)){if(inventory.TryEquip(Item.Id)){Changed?.Invoke();Refresh();}return;}
            confirm.Show("Confirm purchase","Buy "+Item.Name+" for "+inventory.Shop.PriceOf(Item)+" coins?","Buy - "+inventory.Shop.PriceOf(Item),Buy);
        }
        private void Buy()
        {if(Item==null||!inventory.TryBuy(Item.Id))return;game.RequestUiFeedback(UiFeedbackCue.Purchase);Changed?.Invoke();Refresh();}
        /// <summary>Closes the sheet before leaving its shop.</summary>
        public void Hide(){if(Root!=null)Root.gameObject.SetActive(false);if(live!=null)live.gameObject.SetActive(false);if(themePreview!=null)themePreview.gameObject.SetActive(false);}
        private void FlyPreview(){if(live!=null)live.Fly();}
        /// <summary>Plays a short melody with this tap sound (never changes the equipped sound).</summary>
        public void PlaySample(){if(Item==null||Item.Slot!=ShopSlot.Sound||game==null)return;var director=game.GetComponent<AudioDirector>();if(director!=null)director.PreviewTapSound(TapSoundSynth.IndexOf(Item.Id));}
        /// <summary>Instrument of the last sample request (tests).</summary>
        public int LastSample=>game!=null&&game.GetComponent<AudioDirector>()!=null?game.GetComponent<AudioDirector>().PreviewInstrument:-1;
        private void TogglePreviewDark(){if(live!=null)live.SetDark(!live.IsDark);}
    }
}
