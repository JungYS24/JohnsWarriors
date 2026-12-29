using System;
using UnityEngine;
using UnityEngine.UI;

namespace JohnsWarriors.Presentation
{
    // All visual elements are authored in the scene, including the maximum roster.
    [ExecuteAlways]
    public sealed class OutpostUI : MonoBehaviour
    {
        // OS font atlases are transient. Resolve them for both the Scene view and the player.
        // Custom typefaces explicitly assigned by a designer take precedence.
        Font systemFont;
        void OnEnable() => ResolveFonts();
        public void ResolveFonts()
        {
            if(!systemFont){
                systemFont=Font.CreateDynamicFontFromOSFont(
                    new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},16);
                systemFont.hideFlags=HideFlags.DontSave;
            }
            var legacy=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach(var label in GetComponentsInChildren<Text>(true))
                if(!label.font || label.font==legacy) label.font=systemFont;
        }

        void OnDestroy()
        {
            if(!systemFont) return;
            if(Application.isPlaying) Destroy(systemFont);
            else DestroyImmediate(systemFont);
        }

        public Canvas canvas;
        public GraphicRaycaster raycaster;
        public GameObject headquarters, battle, decision, selection, pause;
        public Text time, selected, notice, resources, summary, mapHelp, prompt;
        public Text[] rooms;
        public Text[] speech;
        public RectTransform[] tails;
        public Button[] speeds, tabs;
        public GameObject drawer, options;
        public Button manage, menu, details, signs;
        public Button save, load, slot, home, locate, treatment, accept, decline, resume;
        public ScrollRect[] pages;
        public BaseView camp = new();
        public DispatchView dispatch = new();
        public RecordsView records = new();
        public DemoView demo = new();
        public CompanyView company = new();
        public BattleView arena = new();

        [Serializable] public class BaseView
        {
            public Text stock, reputation, affinity, returned;
            public Button forge, expand, food, medicine, leave, cancel;
            public Button[] roster;
        }
        [Serializable] public class DispatchView
        {
            public Button[] regions, squad, policy;
            public Text board, terms, problem, cost, bonuses, status, log;
            public Button next, depart, recall;
        }
        [Serializable] public class RecordsView
        {
            public Button import, ledger;
            public Text transactions, history;
            public Button[] pay;
        }
        [Serializable] public class DemoView
        {
            public Text goal, quote, issue, queued, active, report, margin, production;
            public Button[] regions;
            public Button edit, depart, cancel, details, forge, expand, next, skip;
        }
        [Serializable] public class CompanyView
        {
            public Text headline, warning, profile, condition, hiring, stock, explanation, results;
            public Button[] people, candidates, goods, scenarios;
            public Button purify, buy, sell, simulate;
        }
        [Serializable] public class BattleView
        {
            public Text round, health, log;
            public Button[] policy;
            public Button recall;
        }
    }
}
