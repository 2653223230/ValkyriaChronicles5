using System;
using UnityEngine;
using UnityEngine.UI;

namespace VC5PvE
{
    public sealed class CardHandView : MonoBehaviour
    {
        public Action<string> Selected;
        public Action<string,Vector2> Dropped;
        public Action<string> DragStarted;
        public Action<string> DragCancelled;
        public Func<Vector2,bool> CanDrop;
        public Action<CardDefinition> Hovered;
        public Action HoverExited;
        public Action<string> AvailabilityHint;
        public Func<Vector2?> AimOrigin;
        public Func<string> SharedDragSummary;
        public Font Font;
        public bool WatercolorCampaign;
        public string CostSuffix = " AP";
        private RectTransform root;
        private Sprite[] unitSprites;
        private static Sprite[] watercolorCardSprites;

        public void Build(RectTransform parent, Font font, Sprite[] portraits = null) { root=parent;Font=font;unitSprites=portraits; }
        public void Render(BattleState state, string selectedId, bool enabled, string selectedUnitId = null)
        {
            foreach(Transform child in root) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            for(int i=0;i<state.Hand.Count;i++)
            {
                var instance=state.Hand[i]; var definition=Definitions.Card(instance); string id=instance.Id;
                var selectedActor = state.FindUnit(selectedUnitId);
                var unavailableReason = CardAimResolver.UnavailableReason(state, id, selectedUnitId);
                var usable = unavailableReason == null;
                var color=definition.AllowedRole.HasValue ? new Color(.045f,.14f,.17f,.96f):new Color(.04f,.115f,.13f,.96f);
                var r=BattleHud.Panel(root,definition.Name,i*248,0,232,212,color,selectedId==id?BattleHud.Gold:BattleHud.Jade);
                var cardGroup=r.gameObject.AddComponent<CanvasGroup>();cardGroup.alpha=usable?1f:.55f;
                var button=r.gameObject.AddComponent<Button>();button.targetGraphic=r.GetComponent<Image>();button.interactable=enabled;
                button.onClick.AddListener(()=>
                {
                    Selected?.Invoke(id);
                    if(!string.IsNullOrEmpty(unavailableReason))AvailabilityHint?.Invoke(id);
                });
                var title=BattleHud.Label(r,"Card name",57,7,definition.AllowedRole.HasValue?122:170,46,25,BattleHud.Gold,Font); title.text=definition.Name;
                BuildApBadge(r, selectedActor == null ? definition.Cost : GrowthRules.CardCost(state, selectedActor, instance));
                if(definition.AllowedRole.HasValue)BuildUserPortrait(r,definition.AllowedRole.Value);
                var role=BattleHud.Label(r,"Executor",14,51,205,33,18,BattleHud.Jade,Font);
                role.text=definition.UserLabel;
                BattleHud.Panel(r,"Card separator",14,81,204,1,new Color(.34f,.49f,.42f,.6f));
                var copy=BattleHud.Label(r,"Card effect",14,96,204,108,18,BattleHud.Paper,Font);copy.text=definition.Description;copy.lineSpacing=.85f;
                var drag=r.gameObject.AddComponent<CardDragInput>();drag.CardId=id;drag.Enabled=enabled;drag.SetSelected(selectedId==id);
                drag.SetUsable(usable);
                drag.Dropped=(card,p)=>Dropped?.Invoke(card,p);
                drag.DragStarted=card=>DragStarted?.Invoke(card);drag.DragCancelled=card=>DragCancelled?.Invoke(card);drag.CanDrop=p=>CanDrop==null || CanDrop(p);
                drag.AimOrigin=AimOrigin;
                drag.Hovered=()=>
                {
                    Hovered?.Invoke(definition);
                    if(!string.IsNullOrEmpty(unavailableReason))AvailabilityHint?.Invoke(id);
                };
                drag.HoverExited=()=>HoverExited?.Invoke();
            }
            var cg=root.GetComponent<CanvasGroup>();
            if(cg==null) cg=root.gameObject.AddComponent<CanvasGroup>();
            cg.interactable=enabled;cg.alpha=enabled?1f:.35f;cg.blocksRaycasts=enabled;
        }
        public sealed class Presentation
        { public string Id,Name,Description,UserLabel,WatercolorMotif;public int Cost;public bool Usable,Draggable,HighlightGold; }
        public void RenderPresentation(System.Collections.Generic.IList<Presentation> cards,string selectedId,bool enabled)
        {
            foreach(Transform child in root)
            {
                var retiring=child.GetComponent<CardDragInput>();
                if(retiring!=null){retiring.DragCancelled=null;retiring.HoverExited=null;}
                child.gameObject.SetActive(false);Destroy(child.gameObject);
            }
            float cardWidth = WatercolorCampaign ? 157f * 1.5f : 216f;
            float cardHeight = WatercolorCampaign ? 137f * 1.5f : 184f;
            float cardScale = (WatercolorCampaign && cards.Count >= 5 && root.rect.width > 0f)
                ? Mathf.Clamp((root.rect.width - (cards.Count - 1) * 8f) / (cards.Count * cardWidth), .74f, 1f)
                : 1f;
            float effWidth = cardWidth * cardScale;
            float spacing = cards.Count <= 1 ? 0f : WatercolorCampaign
                ? Mathf.Min(effWidth + (cardScale < .99f ? 8f : 12f), Mathf.Max(0f, root.rect.width - effWidth) / (cards.Count - 1))
                : Mathf.Min(230f, Mathf.Max(0f, root.rect.width - cardWidth) / (cards.Count - 1));
            float firstX = WatercolorCampaign
                ? (cards.Count <= 1 ? (root.rect.width - effWidth) * .5f : (root.rect.width - (effWidth + spacing * (cards.Count - 1))) * .5f)
                : 0f;
            for(int i=0;i<cards.Count;i++)
            {
                var card=cards[i];string id=card.Id;
                Color paper=WatercolorCampaign?new Color32(255,245,226,255):SharedPaper.Paper;
                Color edge=card.HighlightGold?new Color32(245,190,52,255):(WatercolorCampaign?new Color32(220,190,151,255):SharedPaper.Edge);
                var r=BattleHud.Panel(root,card.Name,firstX+i*spacing,0,cardWidth,cardHeight,paper,edge);
                if (cardScale < .999f) r.localScale = Vector3.one * cardScale;
                var group=r.gameObject.AddComponent<CanvasGroup>();group.alpha=card.Usable?1f:.85f;
                var button=r.gameObject.AddComponent<Button>();button.targetGraphic=r.GetComponent<Image>();button.interactable=enabled;
                button.onClick.AddListener(()=>Selected?.Invoke(id));
                if(WatercolorCampaign)DrawWatercolorCard(r,card);
                else
                {
                    DrawCommandIcon(r,card.Name);
                    var title=BattleHud.Label(r,"Card name",58,12,90,37,24,SharedPaper.Ink,Font);title.text=card.Name;
                    var badge=BattleHud.Panel(r,"Shared card cost",150,14,54,26,new Color(.92f,.88f,.77f));
                    BattleHud.Label(badge,"Cost",5,2,48,24,15,SharedPaper.Ink,Font).text=card.Cost+CostSuffix;
                    var text=BattleHud.Label(r,"Card effect",14,62,188,78,18,SharedPaper.Ink,Font);text.text=card.Description;
                    var role=BattleHud.Label(r,"Executor",14,143,188,30,15,SharedPaper.Green,Font);role.text=card.UserLabel;
                }
                var drag=r.gameObject.AddComponent<CardDragInput>();drag.SharedCardStyle=true;drag.SharedDragSummary=SharedDragSummary;drag.CardId=id;drag.Enabled=enabled;drag.SetSelected(selectedId==id);drag.SetUsable(card.Usable);drag.AllowUnavailableDrag=card.Draggable;
                drag.Dropped=(c,p)=>Dropped?.Invoke(c,p);drag.DragStarted=c=>DragStarted?.Invoke(c);drag.DragCancelled=c=>DragCancelled?.Invoke(c);
                drag.CanDrop=p=>CanDrop==null||CanDrop(p);drag.AimOrigin=AimOrigin;
                drag.Hovered=()=>Hovered?.Invoke(new CardDefinition{Name=card.Name,Description=card.Description,Cost=card.Cost});
                drag.HoverExited=()=>HoverExited?.Invoke();
            }
            var cg=root.GetComponent<CanvasGroup>();if(cg==null)cg=root.gameObject.AddComponent<CanvasGroup>();
            cg.interactable=enabled;cg.blocksRaycasts=enabled;cg.alpha=enabled?1f:.35f;
        }
        private void DrawWatercolorCard(RectTransform card,Presentation data)
        {
            int motif=WatercolorMotifIndex(data.WatercolorMotif);
            var sprites=WatercolorCardSprites();
            if(motif>=0&&motif<sprites.Length&&sprites[motif]!=null)
            {
                var artwork=BattleHud.Rect(card,"Watercolor illustration",4*1.5f,7*1.5f,70*1.5f,70*1.5f).gameObject.AddComponent<Image>();
                artwork.sprite=sprites[motif];artwork.preserveAspect=true;artwork.raycastTarget=false;
            }
            Color accent=WatercolorMotifColor(motif);
            var topRule=BattleHud.Panel(card,"Watercolor motif stripe",0,0,157*1.5f,4*1.5f,accent);
            topRule.GetComponent<Image>().raycastTarget=false;
            int titleSize=data.Name!=null&&data.Name.Length>=4?28:data.Name!=null&&data.Name.Length==3?30:33;
            var title=BattleHud.Label(card,"Card name",76*1.5f,15*1.5f,77*1.5f,28*1.5f,titleSize,SharedPaper.Ink,Font);
            title.text=data.Name;
            title.resizeTextForBestFit=true;title.resizeTextMinSize=20;title.resizeTextMaxSize=title.fontSize;
            title.verticalOverflow=VerticalWrapMode.Truncate;
            var costHost=BattleHud.Rect(card,"Shared card cost",78*1.5f,44*1.5f,70*1.5f,22*1.5f);
            var cost=BattleHud.Label(costHost,"Cost",0,0,70*1.5f,22*1.5f,21,SharedPaper.Ink,Font);cost.text=data.Cost+CostSuffix;
            var user=BattleHud.Label(card,"Executor",76*1.5f,62*1.5f,77*1.5f,14*1.5f,13,SharedPaper.Green,Font);
            user.text=data.UserLabel;user.horizontalOverflow=HorizontalWrapMode.Overflow;user.verticalOverflow=VerticalWrapMode.Overflow;
            var divider=BattleHud.Panel(card,"Watercolor separator",10*1.5f,80*1.5f,137*1.5f,1.5f,new Color(.65f,.47f,.31f,.8f));
            divider.GetComponent<Image>().raycastTarget=false;
            var description=BattleHud.Label(card,"Card effect",10*1.5f,88*1.5f,137*1.5f,49*1.5f,21,SharedPaper.Ink,Font);
            description.text=data.Description;description.lineSpacing=.9f;
            if(CostSuffix!=" AP"){description.resizeTextForBestFit=true;description.resizeTextMinSize=15;description.resizeTextMaxSize=20;}
        }
        private static Color WatercolorMotifColor(int motif)
        {
            switch(motif)
            {
                case 0: return new Color32(177,94,70,255);
                case 1: return new Color32(120,140,104,255);
                case 2: return new Color32(182,125,73,255);
                case 3: return new Color32(104,133,130,255);
                case 4: return new Color32(128,120,156,255);
                default: return new Color(.65f,.49f,.34f);
            }
        }
        private static Sprite[] WatercolorCardSprites()
        {
            if(watercolorCardSprites==null)
            {
                watercolorCardSprites=new Sprite[5];
                for(int i=0;i<watercolorCardSprites.Length;i++)
                    watercolorCardSprites[i]=Resources.Load<Sprite>("VC5CampaignCards/card"+i);
            }
            return watercolorCardSprites;
        }
        private static int WatercolorMotifIndex(string motif)
        {
            switch(motif)
            {
                case "Attack": case "Heavy": case "Pursuit": case "CrossPincer": case "BoulderToss": return 0;
                case "Move": case "Dash": case "SwapPlaces": case "WindPad": return 1;
                case "Charge": case "Shockwave": return 2;
                case "Shield": case "RaisePillar": case "DropBarrel": return 3;
                case "Skill": case "Heal": case "GravityPull": case "TacticalEncore": case "FieldWit": return 4;
                default: return -1;
            }
        }
        static void DrawCommandIcon(RectTransform card,string name)
        {
            var icon=BattleHud.Rect(card,"Command icon",12,13,34,34);
            // Coordinates follow the printed card, with y increasing downwards.
            void Stroke(float x,float y,float dx,float dy)
            {
                var length=Mathf.Sqrt(dx*dx+dy*dy);
                var line=BattleHud.Panel(icon,"Ink",x,y,length,3,SharedPaper.Green);
                line.pivot=new Vector2(0,.5f);
                line.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
                line.GetComponent<Image>().raycastTarget=false;
            }
            switch(name)
            {
                case "治疗": Stroke(16,3,0,26);Stroke(3,16,26,0);break;
                case "护盾": Stroke(4,4,24,0);Stroke(4,4,3,16);Stroke(28,4,-3,16);Stroke(7,20,9,9);Stroke(25,20,-9,9);break;
                case "机动": case "突击":
                    Stroke(2,25,11,-11);Stroke(13,14,6,4);Stroke(19,18,10,-12);Stroke(29,6,-8,0);Stroke(29,6,0,8);break;
                case "战技": Stroke(15,2,-8,16);Stroke(7,18,12,-2);Stroke(19,16,-5,15);Stroke(14,31,15,-20);break;
                default: Stroke(4,29,24,-24);Stroke(2,18,12,12);if(name=="猛攻")Stroke(12,31,21,-21);break;
            }
        }
        public void CancelDragVisuals()
        {
            if(root==null)return;
            foreach(var input in root.GetComponentsInChildren<CardDragInput>())input.CancelVisualDrag();
        }
        public void SetSelection(string cardId)
        {
            if(root==null)return;
            foreach(Transform child in root)
            {
                var drag=child.GetComponent<CardDragInput>();
                // Retired cards await Destroy at end of frame; they must not regain selection.
                if(drag!=null && child.gameObject.activeInHierarchy)drag.SetSelected(drag.CardId==cardId);
            }
        }
        /// <summary>Applies a multi-select state for opt-in shared AP discard selection.</summary>
        public void SetSelections(System.Collections.Generic.ICollection<string> cardIds)
        {
            if(root==null)return;
            var selected=cardIds==null?new System.Collections.Generic.HashSet<string>():new System.Collections.Generic.HashSet<string>(cardIds);
            foreach(var child in root)
            {
                var drag=((Transform)child).GetComponent<CardDragInput>();
                if(drag!=null&&((Transform)child).gameObject.activeInHierarchy)drag.SetSelected(selected.Contains(drag.CardId));
            }
        }
        public static string Role(UnitRole role)
        { return Definitions.UnitName(role); }
        private void BuildUserPortrait(RectTransform card, UnitRole role)
        {
            int index=(int)role;
            if(unitSprites==null || index<0 || index>=unitSprites.Length || unitSprites[index]==null)return;
            var crop=BattleHud.Panel(card,"User portrait",182,7,38,48,new Color(.14f,.28f,.32f));
            crop.gameObject.AddComponent<RectMask2D>();
            // Same source and framing as the approved PartyPanelView portrait, scaled to card size.
            const float scale=38f/78f;
            var portrait=BattleHud.Rect(crop,"Portrait",-43*scale,-20*scale,164*scale,246*scale).gameObject.AddComponent<Image>();
            portrait.sprite=unitSprites[index];portrait.preserveAspect=true;
            Color gold=new Color(.725f,.651f,.42f);
            BattleHud.Panel(crop,"Portrait top border",0,0,38,1,gold);
            BattleHud.Panel(crop,"Portrait bottom border",0,47,38,1,gold);
            BattleHud.Panel(crop,"Portrait left border",0,0,1,48,gold);
            BattleHud.Panel(crop,"Portrait right border",37,0,1,48,gold);
            foreach(var graphic in crop.GetComponentsInChildren<Graphic>())graphic.raycastTarget=false;
        }
        private void BuildApBadge(RectTransform card, int amount)
        {
            var edge = BattleHud.Panel(card,"AP diamond frame",5,-6,38,38,new Color(.035f,.20f,.31f));
            edge.pivot = new Vector2(.5f,.5f); edge.anchoredPosition = new Vector2(24,-13);
            edge.localRotation = Quaternion.Euler(0,0,45);
            edge.GetComponent<Image>().raycastTarget = false;
            var blue = BattleHud.Panel(edge,"AP blue enamel",3,3,32,32,new Color(.08f,.72f,.94f));
            blue.GetComponent<Image>().raycastTarget = false;
            var shine = BattleHud.Panel(blue,"AP rim glint",1,1,30,2,new Color(.65f,.95f,1f));
            shine.GetComponent<Image>().raycastTarget = false;
            var number = BattleHud.Label(card,"AP cost",3,-11,42,48,27,Color.white,Font);
            number.text = amount.ToString(); number.alignment = TextAnchor.MiddleCenter;
            number.verticalOverflow = VerticalWrapMode.Overflow; number.raycastTarget = false;
            var shadow = number.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.02f,.22f,.36f,.9f); shadow.effectDistance = new Vector2(0,-1);
        }
    }
}
