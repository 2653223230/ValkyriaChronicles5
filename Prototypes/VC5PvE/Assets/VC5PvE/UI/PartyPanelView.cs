using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VC5PvE
{
    public static class SharedPaper
    {
        public static readonly Color Paper=new Color32(251,248,239,255);
        public static readonly Color Ink=new Color32(24,58,50,255);
        public static readonly Color Green=new Color32(53,106,84,255);
        public static readonly Color Gold=new Color32(175,137,62,255);
        public static readonly Color Edge=new Color32(201,193,170,255);
    }
    public sealed class PartyPanelView : MonoBehaviour
    {
        public Action<string> SelectUnit;
        private readonly List<Row> rows = new List<Row>();
        private Sprite[] sprites;
        private bool sharedCompactLayout;
        private bool watercolorLayout;
        private sealed class Row
        {
            public RectTransform root, hp; public Image portrait, backing, stripe;
            public Text name, role, health, exhausted; public Button button;
            public readonly List<GameObject> ap = new List<GameObject>();
            public Image[] borders; public string id;
            public Color roleAccent;
        }
        public void Build(RectTransform parent, Font font)
        {
            transform.SetParent(parent,false);
            var panel=BattleHud.Panel(transform,"Party panel",26,160,300,470,new Color(.047f,.145f,.173f,.97f));
            // The component root must share the reference canvas coordinate system.
            var own=(RectTransform)transform;own.anchorMin=Vector2.zero;own.anchorMax=Vector2.one;own.offsetMin=own.offsetMax=Vector2.zero;
            BattleHud.Label(panel,"Party title",18,14,260,27,20,BattleHud.Gold,font).text="出战小队";
            for(int i=0;i<3;i++)
            {
                var r=new Row(); r.root=BattleHud.Panel(panel,"Party row "+i,10,52+i*134,280,124,new Color(.082f,.188f,.224f),BattleHud.Jade);
                r.backing=r.root.GetComponent<Image>();r.borders=new Image[4];
                string[] names={"Top border","Bottom border","Left border","Right border"};
                for(int j=0;j<4;j++){r.borders[j]=r.root.Find(names[j]).GetComponent<Image>();r.borders[j].raycastTarget=false;}
                r.stripe=BattleHud.Panel(r.root,"Selected stripe",0,12,4,98,BattleHud.Gold).GetComponent<Image>();r.stripe.raycastTarget=false;
                var crop=BattleHud.Panel(r.root,"Portrait crop",10,10,78,98,new Color(.14f,.28f,.32f));crop.gameObject.AddComponent<RectMask2D>();
                r.portrait=BattleHud.Rect(crop,"Portrait",-43,-20,164,246).gameObject.AddComponent<Image>();r.portrait.preserveAspect=true;r.portrait.raycastTarget=false;
                r.name=BattleHud.Label(r.root,"Name",101,12,165,28,22,BattleHud.Paper,font);
                r.role=BattleHud.Label(r.root,"Role and status",102,42,166,20,14,BattleHud.Jade,font);
                BattleHud.Panel(r.root,"HP track",101,75,163,16,new Color(.025f,.10f,.13f));
                r.hp=BattleHud.Panel(r.root,"HP fill",103,77,159,12,new Color(.416f,.898f,.639f));
                r.health=BattleHud.Label(r.root,"HP value",210,58,54,16,12,BattleHud.Paper,font);r.health.alignment=TextAnchor.MiddleRight;
                BattleHud.Label(r.root,"AP label",102,97,28,21,13,BattleHud.Jade,font).text="AP";
                r.exhausted=BattleHud.Label(r.root,"No AP",139,96,125,22,14,new Color(.50f,.62f,.61f),font);
                for(int j=0;j<8;j++)
                {
                    var diamond=BattleHud.Panel(r.root,"AP "+(j+1),139+j*27,100,17,17,new Color(.027f,.216f,.329f));
                    diamond.pivot=new Vector2(.5f,.5f);diamond.anchoredPosition=new Vector2(147+j*27,-105);diamond.localRotation=Quaternion.Euler(0,0,45);
                    BattleHud.Panel(diamond,"Blue core",3,3,11,11,new Color(.208f,.812f,1f));r.ap.Add(diamond.gameObject);
                }
                r.button=r.root.gameObject.AddComponent<Button>();r.button.targetGraphic=r.backing;r.button.onClick.AddListener(()=>SelectUnit?.Invoke(r.id));
                foreach(var g in r.root.GetComponentsInChildren<Graphic>())g.raycastTarget=g==r.backing;
                foreach(var t in r.root.GetComponentsInChildren<Text>())t.verticalOverflow=VerticalWrapMode.Overflow;
                rows.Add(r);
            }
            foreach(var t in panel.GetComponentsInChildren<Text>())t.verticalOverflow=VerticalWrapMode.Overflow;
        }
        public void Configure(Sprite[] value){sprites=value;}
        /// <summary>Opt-in wider rows for the shared AP HUD; the personal AP panel keeps its original layout.</summary>
        public void ConfigureSharedLayout(float width)
        {
            sharedCompactLayout=true;watercolorLayout=false;
            var panel=(RectTransform)transform.Find("Party panel");
            if(panel!=null){panel.sizeDelta=new Vector2(width,340);panel.GetComponent<Image>().enabled=false;panel.Find("Party title").gameObject.SetActive(false);}
            for(int i=0;i<rows.Count;i++)
            {
                var rowWidth=width-20;
                var row=rows[i];row.root.anchoredPosition=new Vector2(10,-48-i*92);row.root.sizeDelta=new Vector2(rowWidth,84);
                var top=row.root.Find("Top border") as RectTransform;
                var bottom=row.root.Find("Bottom border") as RectTransform;
                var right=row.root.Find("Right border") as RectTransform;
                if(top!=null)top.sizeDelta=new Vector2(rowWidth,top.sizeDelta.y);
                if(bottom!=null){bottom.anchoredPosition=new Vector2(0,-82);bottom.sizeDelta=new Vector2(rowWidth,bottom.sizeDelta.y);}
                if(right!=null)right.anchoredPosition=new Vector2(rowWidth-2,0);
                row.stripe.rectTransform.sizeDelta=new Vector2(4,60);
                if(right!=null)right.sizeDelta=new Vector2(2,84);
                var left=row.root.Find("Left border") as RectTransform;if(left!=null)left.sizeDelta=new Vector2(2,84);
                var crop=row.root.Find("Portrait crop") as RectTransform;
                if(crop!=null){crop.anchoredPosition=new Vector2(8,-12);crop.sizeDelta=new Vector2(54,58);}
                row.name.rectTransform.anchoredPosition=new Vector2(72,-8);row.name.rectTransform.sizeDelta=new Vector2(width-122,28);
                row.role.rectTransform.anchoredPosition=new Vector2(72,-34);row.role.rectTransform.sizeDelta=new Vector2(width-122,20);
                row.health.rectTransform.anchoredPosition=new Vector2(width-92,-8);
                row.health.rectTransform.sizeDelta=new Vector2(66,16);
                var track=row.root.Find("HP track") as RectTransform;
                if(track!=null){track.anchoredPosition=new Vector2(72,-54);track.sizeDelta=new Vector2(width-96,8);}
                row.hp.anchoredPosition=new Vector2(74,-56);row.hp.sizeDelta=new Vector2(width-100,4);
                row.exhausted.rectTransform.anchoredPosition=new Vector2(72,-64);row.exhausted.rectTransform.sizeDelta=new Vector2(width-96,18);
            }
        }
        /// <summary>Approved warm-watercolor three-row layout for the 1920x1080 shared AP canvas.</summary>
        public void ConfigureWatercolorLayout()
        {
            sharedCompactLayout=true;watercolorLayout=true;
            var own=(RectTransform)transform;
            own.anchorMin=own.anchorMax=new Vector2(0,1);own.pivot=new Vector2(0,1);
            own.anchoredPosition=new Vector2(27,-136.5f);own.sizeDelta=new Vector2(348,273);

            var panel=transform.Find("Party panel") as RectTransform;
            if(panel!=null)
            {
                panel.anchorMin=panel.anchorMax=new Vector2(0,1);panel.pivot=new Vector2(0,1);
                panel.anchoredPosition=Vector2.zero;panel.sizeDelta=new Vector2(348,273);
                var image=panel.GetComponent<Image>();if(image!=null)image.enabled=false;
                var title=panel.Find("Party title");if(title!=null)title.gameObject.SetActive(false);
            }

            const float rowWidth=348f,rowHeight=87f,rowStep=93f;
            for(int i=0;i<rows.Count;i++)
            {
                var row=rows[i];
                row.root.anchoredPosition=new Vector2(0,-i*rowStep);row.root.sizeDelta=new Vector2(rowWidth,rowHeight);
                var top=row.root.Find("Top border") as RectTransform;
                var bottom=row.root.Find("Bottom border") as RectTransform;
                var left=row.root.Find("Left border") as RectTransform;
                var right=row.root.Find("Right border") as RectTransform;
                if(top!=null)top.sizeDelta=new Vector2(rowWidth,2);
                if(bottom!=null){bottom.anchoredPosition=new Vector2(0,-(rowHeight-2));bottom.sizeDelta=new Vector2(rowWidth,2);}
                if(left!=null)left.sizeDelta=new Vector2(6,rowHeight);
                if(right!=null){right.anchoredPosition=new Vector2(rowWidth-2,0);right.sizeDelta=new Vector2(2,rowHeight);}

                var crop=row.root.Find("Portrait crop") as RectTransform;
                if(crop!=null){crop.anchoredPosition=new Vector2(12,-7.5f);crop.sizeDelta=new Vector2(70.5f,70.5f);}
                row.stripe.rectTransform.anchoredPosition=new Vector2(6,0);row.stripe.rectTransform.sizeDelta=new Vector2(3,87);
                row.name.rectTransform.anchoredPosition=new Vector2(94.5f,-3);row.name.rectTransform.sizeDelta=new Vector2(165,36);row.name.fontSize=29;
                row.health.rectTransform.anchoredPosition=new Vector2(274.5f,-9);row.health.rectTransform.sizeDelta=new Vector2(63,24);row.health.fontSize=20;
                var track=row.root.Find("HP track") as RectTransform;
                if(track!=null){track.anchoredPosition=new Vector2(94.5f,-58.5f);track.sizeDelta=new Vector2(235.5f,4.5f);}
                row.hp.anchoredPosition=new Vector2(94.5f,-58.5f);row.hp.sizeDelta=new Vector2(235.5f,4.5f);
                row.role.rectTransform.anchoredPosition=new Vector2(94.5f,-34.5f);row.role.rectTransform.sizeDelta=new Vector2(252,24);row.role.fontSize=18;
                row.exhausted.rectTransform.anchoredPosition=new Vector2(94.5f,-64.5f);row.exhausted.rectTransform.sizeDelta=new Vector2(252,20);row.exhausted.fontSize=15;
                var apLabel=row.root.Find("AP label");if(apLabel!=null)apLabel.gameObject.SetActive(false);
                foreach(var ap in row.ap)ap.SetActive(false);
            }
        }
        /// <summary>Highlights valid card executors in the shared AP presentation only.</summary>
        public void SetSharedExecutors(System.Collections.Generic.IEnumerable<string> ids)
        {
            var valid=ids==null?new System.Collections.Generic.HashSet<string>():new System.Collections.Generic.HashSet<string>(ids);
            foreach(var row in rows)
            {
                if(string.IsNullOrEmpty(row.id))continue;
                if(watercolorLayout)
                {
                    bool legal=valid.Contains(row.id);
                    for(int i=0;i<row.borders.Length;i++)
                        if(i!=2&&row.borders[i]!=null)row.borders[i].color=legal?SharedPaper.Gold:Color.clear;
                    if(row.borders.Length>2&&row.borders[2]!=null)row.borders[2].color=row.roleAccent;
                }
                else
                {
                    var color=valid.Contains(row.id)?SharedPaper.Gold:SharedPaper.Edge;
                    foreach(var border in row.borders)if(border!=null)border.color=color;
                }
            }
        }
        public string UnitAtScreen(Vector2 screenPosition)
        {
            var canvas=GetComponentInParent<Canvas>();
            Camera camera=canvas!=null && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            foreach(var row in rows)
                if(!string.IsNullOrEmpty(row.id) && row.button!=null && row.button.interactable && row.root.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(row.root,screenPosition,camera))return row.id;
            return null;
        }
        public void Render(BattleState state,UnitState selected,bool busy)
        {
            int i=0;foreach(var u in state.Units)
            {
                if(u.Team!=Team.Player || i>=rows.Count)continue;var r=rows[i++];r.id=u.Id;
                bool chosen=selected!=null && selected.Id==u.Id;bool alive=u.IsAlive;
                r.root.name="Party row "+u.Id;r.name.text=BattleHud.Name(u.Role);r.name.color=chosen?BattleHud.Gold:BattleHud.Paper;
                r.backing.color=chosen?new Color(.14f,.26f,.245f):new Color(.082f,.188f,.224f);
                r.stripe.gameObject.SetActive(chosen);foreach(var b in r.borders)b.color=chosen?BattleHud.Gold:new Color(.255f,.396f,.42f);
                r.role.text=!alive?"失去战斗能力":u.Shield>0?"护盾 "+u.Shield:u.InspireExpiresRound>0?"鼓舞 · 下次伤害+"+Mathf.Max(1,u.InspireBonus):Definitions.PartyDescription(u.Role);
                r.health.text=Mathf.Max(0,u.Hp)+" / "+u.MaxHp;
                float ratio=u.MaxHp>0?Mathf.Clamp01((float)u.Hp/u.MaxHp):0;r.hp.sizeDelta=new Vector2(159*ratio,12);
                r.hp.GetComponent<Image>().color=HealthBarColor.Evaluate(ratio);
                for(int j=0;j<r.ap.Count;j++)r.ap[j].SetActive(alive && j<u.Ap);
                r.exhausted.text=!alive?"已倒下":u.Ap<=0?"行动耗尽":"";
                r.portrait.color=alive?Color.white:new Color(.42f,.42f,.42f,.7f);
                if(sprites!=null && (int)u.Role<sprites.Length)r.portrait.sprite=sprites[(int)u.Role];
                r.button.interactable=alive && !busy && (state.Phase==BattlePhase.Player||state.Phase==BattlePhase.Deployment);
            }
        }
        public void RenderPresentation(BattleState state,UnitState selected,bool busy,
            System.Func<string,string> name,System.Func<string,string> weapon,System.Func<string,string> status)
        {
            Render(state,selected,busy);int i=0;
            foreach(var u in state.Units)
            {
                if(u.Team!=Team.Player||i>=rows.Count)continue;var row=rows[i++];
                row.backing.color=watercolorLayout?new Color32(255,245,226,255):SharedPaper.Paper;row.stripe.color=SharedPaper.Gold;
                bool chosen=selected!=null&&selected.Id==u.Id;
                row.name.color=chosen?SharedPaper.Gold:SharedPaper.Ink;row.health.color=SharedPaper.Ink;
                var roleColor=watercolorLayout?RoleAccent(u.Role):SharedPaper.Green;
                row.roleAccent=roleColor;
                row.role.color=watercolorLayout?new Color32(94,67,49,255):SharedPaper.Green;
                row.exhausted.color=watercolorLayout?new Color32(94,67,49,255):SharedPaper.Green;
                if(watercolorLayout)
                {
                    foreach(var border in row.borders)if(border!=null)border.color=Color.clear;
                    if(row.borders.Length>2&&row.borders[2]!=null)row.borders[2].color=roleColor;
                    var track=row.root.Find("HP track");var trackImage=track==null?null:track.GetComponent<Image>();
                    if(trackImage!=null)trackImage.color=Color.clear;
                }
                row.name.text=name(u.Id);row.role.text=weapon(u.Id);row.role.fontSize=watercolorLayout?18:14;
                row.root.Find("AP label").gameObject.SetActive(false);
                foreach(var ap in row.ap)ap.SetActive(false);
                row.exhausted.rectTransform.anchoredPosition=watercolorLayout?new Vector2(94.5f,-64.5f):sharedCompactLayout?new Vector2(72,-64):new Vector2(101,-96);
                row.exhausted.rectTransform.sizeDelta=watercolorLayout?new Vector2(252,20):sharedCompactLayout?new Vector2(row.root.sizeDelta.x-96,18):new Vector2(166,24);
                if(watercolorLayout)row.exhausted.fontSize=15;
                row.exhausted.text=u.IsAlive?status(u.Id):"已倒下";
                row.health.rectTransform.anchoredPosition=watercolorLayout?new Vector2(274.5f,-9):sharedCompactLayout?new Vector2(row.root.sizeDelta.x-92,-8):new Vector2(101,-58);
                row.health.rectTransform.sizeDelta=watercolorLayout?new Vector2(63,24):sharedCompactLayout?new Vector2(66,16):new Vector2(163,18);
                if(watercolorLayout)row.health.fontSize=20;
                row.health.text=u.Hp+" / "+u.MaxHp+(u.Shield>0&&!watercolorLayout?"   盾 "+u.Shield:"");
                if(sharedCompactLayout)
                {
                    float ratio=u.MaxHp>0?Mathf.Clamp01((float)u.Hp/u.MaxHp):0;
                    var track=row.root.Find("HP track") as RectTransform;
                    float trackWidth=track!=null?track.sizeDelta.x:row.root.sizeDelta.x-80;
                    row.hp.sizeDelta=new Vector2(trackWidth*ratio,watercolorLayout?4.5f:row.hp.sizeDelta.y);
                    if(watercolorLayout)row.hp.GetComponent<Image>().color=new Color32(132,155,128,255);
                }
            }
        }
        private static Color RoleAccent(UnitRole role)
        {
            switch(role)
            {
                case UnitRole.Warrior:return new Color32(182,94,63,255);
                case UnitRole.Shooter:return new Color32(141,113,80,255);
                case UnitRole.Mage:return new Color32(119,118,158,255);
                case UnitRole.Support:return new Color32(141,113,80,255);
                default:return SharedPaper.Green;
            }
        }
    }
}
