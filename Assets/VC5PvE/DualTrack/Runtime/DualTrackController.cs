using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using VC5PvE.SharedAP;
using UnityEngine;
using UnityEngine.EventSystems;

namespace VC5PvE.DualTrack
{
    public enum DualInputStep
    {
        Idle,
        CardFirstTarget,
        CardSecondTarget,
        EndTurnDiscard
    }

    /// <summary>
    /// Main battle & Stage 1-2 campaign controller for the Dual-Track PvE experience.
    /// Supports one-step board/ally card drops, click-to-play, domino chain animations,
    /// simplified unit/prop inspection, camera orbit, and Stage 1 8-step hand-holding tutorial.
    /// </summary>
    public sealed class DualTrackController : MonoBehaviour
    {
        [Header("Scene & Presentation Assets")]
        public Camera ViewCamera;
        public Font UiFont;
        public Sprite[] UnitSprites;
        public Sprite[] ScenerySprites;
        public AudioClip[] SoundClips;
        public GameObject[] TreePrefabs, RockPrefabs, ShrubPrefabs, RuinPrefabs;
        public Texture2D GroundAtlas;
        public Texture2D[] CampaignLandscapes;
        public bool AutoStartOnAwake = true;
        public bool ShowTitleScreenOnStart = true;

        public DState State { get; private set; }
        public BoardView Board { get; private set; }
        public DualTrackHud Hud { get; private set; }
        public DualTrackPropView PropView { get; private set; }
        public DualTrackPreviewOverlay PreviewOverlay { get; private set; }

        public DualInputStep InputStep { get; private set; }
        public bool Busy { get; private set; }
        public string SelectedUnitId { get; private set; }
        public string InspectedUnitId { get; private set; }
        public DPos? InspectedPropCell { get; private set; }
        public DAttackMode SelectedAttackMode => GetAttackModeForUnit(SelectedUnitId);
        public bool PureAimMode { get; private set; }

        public string ActiveCardId { get; private set; }
        public bool IsDraggingCard { get; private set; }
        public string DragGhostSummary { get; private set; } = "";
        public DPlan LivePreview { get; private set; }
        public int PreviewEnergyCost => LivePreview != null && LivePreview.Valid ? LivePreview.EnergySpent : 0;
        public int PreviewEnergyGain => LivePreview != null && LivePreview.Valid ? LivePreview.EnergyGained : 0;
        public string TopBannerHint { get; private set; } = "";

        public int TutorialStep { get; private set; }
        public bool IsTitleScreenOpen { get; private set; }
        public bool TutorialModalConfirmSkip { get; private set; }
        public bool ShowStage2BasicUnlockPopup { get; private set; }
        public bool ChoosingStage2ReplayReward { get; private set; }
        public bool TutorialAllowsEndTurn => TutorialStep == 0;
        public bool IsHudHandVisible => State != null && !State.HandHidden && (TutorialStep == 0 || TutorialStep >= 7);
        public bool IsHudEnergyVisible => State != null && (TutorialStep == 0 || TutorialStep >= 8);

        public bool InEndTurnDiscardMode => InputStep == DualInputStep.EndTurnDiscard;
        public readonly HashSet<string> EndTurnDiscardIds = new HashSet<string>();
        public IReadOnlyList<DCard> CurrentRewardChoices => DualTrackCampaign.Stage1RewardPool;
        public IEnumerable<string> HighlightedAllyIds => highlightedAllies;

        private List<DCardInstance> campaignDeck = new List<DCardInstance>();
        private DState stageSnapshot;
        private int runSeed = 17;
        private int renderedStage = int.MinValue;
        private AudioSource audioSource;
        private SharedCampaignScenery scenery;

        // Pending two-step card state
        private string firstStepUnitId;
        private DPos? firstStepCell;
        private DPos? hoveredCell;
        private int ignoreClickFrame = -1;

        private readonly HashSet<DPos> freeMoveCells = new HashSet<DPos>();
        private readonly HashSet<DPos> freeAttackCells = new HashSet<DPos>();
        private readonly HashSet<DPos> validCardCells = new HashSet<DPos>();
        private readonly HashSet<string> highlightedAllies = new HashSet<string>();
        private readonly Dictionary<string, DAttackMode> unitAttackModes = new Dictionary<string, DAttackMode>();

        // Board Orbit & Zoom state
        private const float DefaultOrthoSize = 6.35f;
        private const float MinOrthoSize = 3.8f;
        private const float MaxOrthoSize = 7.2f;
        private Camera orbitCamera;
        private Vector3 initialCamPos;
        private Quaternion initialCamRot;
        private Vector2 orbitStart;
        private float orbitStartAngle, orbitAngle;
        private float targetOrthoSize = DefaultOrthoSize;
        private bool orbitCaptured, orbitMoved;

        DCardInstance ActiveCard => State == null || string.IsNullOrEmpty(ActiveCardId)
            ? null
            : State.Hand.FirstOrDefault(c => c.Id == ActiveCardId);

        bool CanAct => State != null && !Busy && !IsTitleScreenOpen &&
            (State.Phase == DPhase.Player || State.Phase == DPhase.DiscardingForCard) &&
            !TutorialModalConfirmSkip && !ShowStage2BasicUnlockPopup;

        void Start()
        {
            if (AutoStartOnAwake)
            {
                BuildPresentation();
                StartNewCampaign(false, showTitle: ShowTitleScreenOnStart);
            }
        }

        public void BuildPresentation()
        {
            if (ViewCamera == null) ViewCamera = Camera.main;
            if (ViewCamera == null)
            {
                var camGo = new GameObject("DualTrack Camera");
                camGo.transform.SetParent(transform);
                ViewCamera = camGo.AddComponent<Camera>();
                ViewCamera.tag = "MainCamera";
                ViewCamera.orthographic = true;
                ViewCamera.orthographicSize = 6.35f;
                Vector3 lookTarget = new Vector3(.1f, -.55f, -.05f);
                camGo.transform.position = lookTarget + new Vector3(10f, 11f, -10f);
                camGo.transform.LookAt(lookTarget);
            }

            if (Board == null)
            {
                Board = GetComponentInChildren<BoardView>(true);
                if (Board == null)
                {
                    var bGo = new GameObject("DualTrack Board");
                    bGo.transform.SetParent(transform);
                    Board = bGo.AddComponent<BoardView>();
                    Board.UnitSprites = UnitSprites;
                    Board.TreePrefabs = TreePrefabs;
                    Board.RockPrefabs = RockPrefabs;
                    Board.ShrubPrefabs = ShrubPrefabs;
                    Board.RuinPrefabs = RuinPrefabs;
                    Board.GroundAtlas = GroundAtlas;
                    Board.ScenerySprites = ScenerySprites;
                    Board.ShowPersonalAp = false;
                    Board.ShowEnemyHpValue = true;
                }
            }

            if (PropView == null)
            {
                PropView = Board.GetComponent<DualTrackPropView>();
                if (PropView == null) PropView = Board.gameObject.AddComponent<DualTrackPropView>();
                PropView.Configure(Board, ViewCamera);
            }

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform);
            }

            if (Hud == null)
            {
                Hud = GetComponentInChildren<DualTrackHud>(true);
                if (Hud == null)
                {
                    var hudGo = new GameObject("DualTrack HUD", typeof(RectTransform));
                    hudGo.transform.SetParent(transform);
                    Hud = hudGo.AddComponent<DualTrackHud>();
                    Hud.Build(this);
                }
            }

            if (PreviewOverlay == null)
            {
                PreviewOverlay = Hud.GetComponent<DualTrackPreviewOverlay>();
                if (PreviewOverlay == null)
                {
                    PreviewOverlay = Hud.gameObject.AddComponent<DualTrackPreviewOverlay>();
                    PreviewOverlay.Initialize((RectTransform)Hud.transform, Board, ViewCamera,
                        UiFont != null ? UiFont : Resources.GetBuiltinResource<Font>("Arial.ttf"));
                }
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                    audioSource.playOnAwake = false;
                    audioSource.spatialBlend = 0f;
                }
            }

            RefreshAllVisuals();
        }

        public void StartNewCampaign(bool skipTutorial = false, bool showTitle = false)
        {
            StopAllCoroutines();
            Busy = false;
            IsTitleScreenOpen = showTitle;
            runSeed = 17;
            campaignDeck = DualTrackCampaign.CreateInitialDeck();
            var stage1 = DualTrackCampaign.CreateStage1(runSeed, campaignDeck);
            if (skipTutorial)
                DualTrackCampaign.AdvanceStage1ToAct2(stage1);
            stageSnapshot = stage1.Clone();
            LoadBattleState(stage1, startTutorial: !skipTutorial);
            if (showTitle) Hud?.TitleOverlay?.ShowImmediate();
            else Hud?.TitleOverlay?.HideImmediate();
        }

        public void DismissTitleAndBegin(bool skipTutorial)
        {
            IsTitleScreenOpen = false;
            Hud?.TitleOverlay?.HideImmediate();
            if (skipTutorial)
                StartNewCampaign(skipTutorial: true, showTitle: false);
            else
                RefreshAllVisuals();
        }

        public void ChooseStage1Reward(DCard chosen)
        {
            if (Busy || State == null || State.Stage != 1 || State.Phase != DPhase.Won) return;
            var rewardInst = new DCardInstance { Id = "dt-reward-s1", Kind = chosen };
            campaignDeck.Add(rewardInst);
            var stage2 = DualTrackCampaign.CreateStage2(runSeed + 101, campaignDeck, rewardInst.Id);
            stageSnapshot = stage2.Clone();
            LoadBattleState(stage2, startTutorial: false);
            ShowStage2BasicUnlockPopup = true;
            TopBannerHint = "第 2 关 · 乱石山谷：已解锁【普攻 / 战技】二选一，新牌「" + DualTrackCopy.CardName(chosen) + "」已上手！";
            RefreshAllVisuals();
        }

        public void DismissStage2BasicUnlockPopup()
        {
            ShowStage2BasicUnlockPopup = false;
            RefreshAllVisuals();
        }

        public void OpenStage2RewardRepick()
        {
            if (Busy || State == null || State.Stage < 2 || State.Phase != DPhase.Won) return;
            ChoosingStage2ReplayReward = true;
            Hud?.Render();
        }

        public void ReplayStage2WithReward(DCard chosen)
        {
            if (Busy) return;
            ChoosingStage2ReplayReward = false;
            runSeed += 17;
            campaignDeck = DualTrackCampaign.CreateInitialDeck();
            var rewardInst = new DCardInstance { Id = "dt-reward-s1", Kind = chosen };
            campaignDeck.Add(rewardInst);
            var stage2 = DualTrackCampaign.CreateStage2(runSeed + 101, campaignDeck, rewardInst.Id);
            stageSnapshot = stage2.Clone();
            LoadBattleState(stage2, startTutorial: false);
            TopBannerHint = "第 2 关 · 乱石山谷：新牌「" + DualTrackCopy.CardName(chosen) + "」已上手，换种套路再战！";
            RefreshAllVisuals();
        }

        public void RetryCurrentStage()
        {
            if (Busy || stageSnapshot == null) return;
            bool tut = stageSnapshot.Stage == 1 && stageSnapshot.Act == 1;
            LoadBattleState(stageSnapshot.Clone(), startTutorial: tut);
        }

        public void LoadBattleState(DState next, bool startTutorial)
        {
            StopAllCoroutines();
            Busy = false;
            ResetBoardOrbit();
            State = next;
            TutorialModalConfirmSkip = false;
            ShowStage2BasicUnlockPopup = false;
            ChoosingStage2ReplayReward = false;
            TutorialStep = startTutorial ? 1 : 0;
            SelectedUnitId = null;
            InspectedUnitId = null;
            InspectedPropCell = null;
            PureAimMode = false;
            unitAttackModes.Clear();
            ResetActiveInput();

            if (!startTutorial)
            {
                var firstAlly = State.Units.FirstOrDefault(u => u.Player && u.Alive);
                if (firstAlly != null) SelectUnitInternal(firstAlly.Id);
                TopBannerHint = DualTrackCopy.StageSubtitle(State);
            }
            else
            {
                SelectedUnitId = "vanguard";
                InspectedUnitId = "vanguard";
                SyncTutorialBanner();
            }

            RefreshAllVisuals();
        }

        void SyncTutorialBanner()
        {
            if (TutorialStep > 0)
            {
                DualTrackCopy.TutorialCopy(TutorialStep, out string title, out _);
                TopBannerHint = title;
            }
        }

        void Update()
        {
            if (ViewCamera != null && ViewCamera.orthographic)
                HandleCameraZoom();

            if (!CanAct || Board == null)
            {
                CancelOrbit();
                return;
            }
            if (Input.touchCount >= 2)
            {
                CancelOrbit();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                CancelOrbit();
                CancelActiveInput();
                return;
            }
            if (IsDraggingCard || State.Phase == DPhase.DiscardingForCard || InEndTurnDiscardMode)
            {
                CancelOrbit();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab) && ActiveCardId == null && State.Phase == DPhase.Player)
            {
                ToggleSelectedAttackMode();
                return;
            }

            HandlePointer(Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButton(0), Input.GetMouseButtonUp(0));
        }

        void HandlePointer(Vector2 screenPos, bool down, bool held, bool up)
        {
            bool canOrbitNow = TutorialStep == 0 && InputStep == DualInputStep.Idle && ActiveCardId == null;
            if (orbitCaptured)
            {
                if (canOrbitNow && (held || up)) UpdateOrbitDrag(screenPos);
                if (!canOrbitNow || up || !held) CancelOrbit();
                return;
            }

            bool overUi = IsPointerOverBlockingUi(screenPos, out string partyId);
            if (overUi)
            {
                if (partyId == null && hoveredCell.HasValue)
                {
                    hoveredCell = null;
                    ClearLivePreview();
                    PreviewOverlay?.ClearEnemyThreatCells();
                }
                return;
            }

            if (down && Time.frameCount != ignoreClickFrame && canOrbitNow && IsBlankBoardSpace(screenPos))
            {
                orbitCaptured = true;
                orbitStart = screenPos;
                orbitStartAngle = orbitAngle;
                return;
            }

            if (!TryPickBoardCell(screenPos, out DPos cell))
            {
                if (hoveredCell.HasValue)
                {
                    hoveredCell = null;
                    ClearLivePreview();
                    PreviewOverlay?.ClearEnemyThreatCells();
                }
                return;
            }

            if (!hoveredCell.HasValue || hoveredCell.Value != cell)
            {
                hoveredCell = cell;
                UpdateHoverPreviewAtCell(cell);
            }

            if (down && Time.frameCount != ignoreClickFrame)
                OnBoardCellClicked(cell);
        }

        bool IsPointerOverBlockingUi(Vector2 screenPos, out string partyUnitId)
        {
            partyUnitId = null;
            if (EventSystem.current == null) return false;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPos }, hits);
            if (hits.Count == 0) return false;
            partyUnitId = Hud?.PartyUnitAtScreen(screenPos);
            return true;
        }

        bool IsBlankBoardSpace(Vector2 screenPos)
        {
            if (ViewCamera == null || !ViewCamera.pixelRect.Contains(screenPos)) return false;
            if (PickUnitByPortrait(screenPos) != null) return false;
            if (!Board.ScreenToGrid(screenPos, out var g)) return true;
            var c = new DPos(g.X, g.Y);
            return State.UnitAt(c) == null && !State.PropsAt(c).Any() &&
                   !freeMoveCells.Contains(c) && !freeAttackCells.Contains(c);
        }

        void UpdateOrbitDrag(Vector2 pos)
        {
            float vp = Mathf.Max(1f, Mathf.Min(ViewCamera.pixelWidth, ViewCamera.pixelHeight));
            float dx = pos.x - orbitStart.x;
            if (!orbitMoved && Mathf.Abs(dx) < Mathf.Max(6f, vp * .012f)) return;
            orbitMoved = true;
            if (orbitCamera != ViewCamera)
            {
                orbitCamera = ViewCamera;
                initialCamPos = ViewCamera.transform.position;
                initialCamRot = ViewCamera.transform.rotation;
            }
            orbitAngle = Mathf.Repeat(orbitStartAngle + dx * 180f / vp, 360f);
            var rot = Quaternion.AngleAxis(orbitAngle, Vector3.up);
            ViewCamera.transform.SetPositionAndRotation(rot * initialCamPos, rot * initialCamRot);
            Board.FaceSceneryToCamera();
        }

        void HandleCameraZoom()
        {
            if (IsDraggingCard || State == null || State.Phase == DPhase.Won || State.Phase == DPhase.Lost)
                return;

            // Mobile two-finger pinch zoom
            if (Input.touchCount == 2)
            {
                var t0 = Input.GetTouch(0);
                var t1 = Input.GetTouch(1);
                Vector2 prev0 = t0.position - t0.deltaPosition;
                Vector2 prev1 = t1.position - t1.deltaPosition;
                float prevDist = (prev0 - prev1).magnitude;
                float curDist = (t0.position - t1.position).magnitude;
                float delta = curDist - prevDist;
                if (Mathf.Abs(delta) > .5f)
                    targetOrthoSize = Mathf.Clamp(targetOrthoSize - delta * .006f, MinOrthoSize, MaxOrthoSize);
            }
            else
            {
                // PC mouse wheel zoom
                float scroll = Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll) > .01f && !IsPointerOverBlockingUi(Input.mousePosition, out _))
                    targetOrthoSize = Mathf.Clamp(targetOrthoSize - scroll * .45f, MinOrthoSize, MaxOrthoSize);
            }

            ViewCamera.orthographicSize = Mathf.Lerp(ViewCamera.orthographicSize, targetOrthoSize, Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
        }

        void CancelOrbit() { orbitCaptured = false; orbitMoved = false; }
        void ResetBoardOrbit()
        {
            CancelOrbit();
            orbitAngle = 0f;
            targetOrthoSize = DefaultOrthoSize;
            if (ViewCamera != null && ViewCamera.orthographic)
                ViewCamera.orthographicSize = DefaultOrthoSize;
            if (orbitCamera != null && orbitCamera == ViewCamera)
            {
                ViewCamera.transform.SetPositionAndRotation(initialCamPos, initialCamRot);
                Board?.FaceSceneryToCamera();
            }
        }

        bool TryPickBoardCell(Vector2 screenPos, out DPos cell)
        {
            cell = default;
            if (Board == null) return false;

            // Ground-first for movement/empty-cell selection so tall sprites don't hijack empty tiles behind them!
            if (Board.ScreenToGrid(screenPos, out var ground))
            {
                var floor = new DPos(ground.X, ground.Y);
                if (ActiveCard != null)
                {
                    var mode = DualTrackRules.TargetMode(ActiveCard.Kind);
                    if ((mode == DCardTargetMode.EmptyCell || mode == DCardTargetMode.AnyCell ||
                         mode == DCardTargetMode.EmptyCellDir || InputStep == DualInputStep.CardSecondTarget) &&
                        validCardCells.Contains(floor))
                    {
                        cell = floor;
                        return true;
                    }
                }
                else if (InputStep == DualInputStep.Idle &&
                         (freeMoveCells.Contains(floor) || freeAttackCells.Contains(floor)) &&
                         State.UnitAt(floor) == null)
                {
                    cell = floor;
                    return true;
                }
            }

            string hitUnit = PickUnitByPortrait(screenPos);
            if (hitUnit != null)
            {
                var u = State.FindUnit(hitUnit);
                if (u != null && u.Alive) { cell = u.Position; return true; }
            }

            if (Board.ScreenToGrid(screenPos, out var fallback))
            {
                cell = new DPos(fallback.X, fallback.Y);
                return true;
            }
            return false;
        }

        string PickUnitByPortrait(Vector2 screenPos)
        {
            if (Board == null || ViewCamera == null) return null;
            var views = Board.GetComponentsInChildren<UnitView>();
            var candidates = State.Units.Where(u => u.Alive).Select(u => new
            {
                Unit = u,
                Dist = Vector2.Distance(screenPos, ViewCamera.WorldToScreenPoint(Board.World(new GridPos(u.Position.X, u.Position.Y)))),
                OnSprite = views.Any(v => v.UnitId == u.Id && v.ContainsScreenPoint(screenPos))
            }).Where(x => x.OnSprite || x.Dist < 22f).ToList();

            return candidates
                .OrderByDescending(x => IsPreferredUnitCandidate(x.Unit))
                .ThenBy(x => x.Dist)
                .Select(x => x.Unit.Id)
                .FirstOrDefault();
        }

        bool IsPreferredUnitCandidate(DUnit u)
        {
            if (ActiveCard != null)
                return validCardCells.Contains(u.Position) || highlightedAllies.Contains(u.Id);
            return !u.Player && freeAttackCells.Contains(u.Position) || u.Player;
        }

        // ===================== TUTORIAL GATING =====================

        public bool TutorialAllowsCard(DCardInstance card)
        {
            if (TutorialStep == 0 || card == null) return true;
            if (TutorialStep == 9) return card.Kind == DCard.RaisePillar;
            if (TutorialStep == 16) return card.Kind == DCard.CrossPincer;
            return false;
        }

        bool TutorialAllowsUnitSelect(string unitId)
        {
            if (TutorialStep == 0) return true;
            if (TutorialStep == 4 || TutorialStep == 5 || TutorialStep == 10 || TutorialStep == 11 || TutorialStep == 12) return unitId == "vanguard";
            if (TutorialStep == 13) return unitId == "mage";
            if (TutorialStep == 14 || TutorialStep == 15) return unitId == "archer";
            return false;
        }

        bool TutorialAllowsFreeAction(DAction action)
        {
            if (TutorialStep == 0) return true;
            if (TutorialStep == 4)
                return action.Kind == DActionKind.FreeMove && action.ActorId == "vanguard" && action.TargetCell == new DPos(1, 3); // B4
            if (TutorialStep == 5)
                return action.Kind == DActionKind.FreeAttack && action.ActorId == "vanguard" && action.TargetId == "scout_intro"; // B3
            if (TutorialStep == 10)
                return action.Kind == DActionKind.FreeMove && action.ActorId == "vanguard" && action.TargetCell == new DPos(1, 3); // B4
            if (TutorialStep == 11)
                return action.Kind == DActionKind.FreeAttack && action.ActorId == "vanguard" && action.TargetId == "scout_a"; // B3
            if (TutorialStep == 12)
                return action.Kind == DActionKind.FreeMove && action.ActorId == "vanguard" && action.TargetCell == new DPos(2, 2); // C3
            if (TutorialStep == 13)
                return action.Kind == DActionKind.FreeAttack && action.ActorId == "mage" &&
                       (action.TargetCell == new DPos(3, 2) || action.TargetId == "captain"); // D3
            if (TutorialStep == 14)
                return action.Kind == DActionKind.FreeAttack && action.ActorId == "archer" &&
                       (action.TargetId == "crossbow_a" || action.TargetCell == new DPos(4, 2)); // E3
            if (TutorialStep == 15)
                return action.Kind == DActionKind.FreeMove && action.ActorId == "archer" && action.TargetCell == new DPos(4, 2); // E3
            return false;
        }

        bool TutorialAllowsCardCommit(DCardInstance card, DAction action)
        {
            if (TutorialStep == 0) return true;
            if (TutorialStep == 9)
                return card != null && card.Kind == DCard.RaisePillar && action.TargetCell == new DPos(1, 1); // B2
            if (TutorialStep == 16)
                return card != null && card.Kind == DCard.CrossPincer &&
                       (action.TargetId == "captain" || action.TargetCell == new DPos(3, 2)); // D3
            return false;
        }

        void AdvanceTutorialAfterAction(DAction action, DPlan plan, DCard? playedKind)
        {
            if (TutorialStep == 0) return;
            if (TutorialStep == 4 && action.Kind == DActionKind.FreeMove && action.ActorId == "vanguard")
                TutorialStep = 5;
            else if (TutorialStep == 5 && (action.Kind == DActionKind.FreeAttack || plan.TriggeredAct2Transition))
                TutorialStep = 6;
            else if (TutorialStep == 9 && playedKind == DCard.RaisePillar)
                TutorialStep = 10;
            else if (TutorialStep == 10 && action.Kind == DActionKind.FreeMove && action.ActorId == "vanguard")
                TutorialStep = 11;
            else if (TutorialStep == 11 && action.Kind == DActionKind.FreeAttack && action.ActorId == "vanguard")
                TutorialStep = 12;
            else if (TutorialStep == 12 && action.Kind == DActionKind.FreeMove && action.ActorId == "vanguard")
                TutorialStep = 13;
            else if (TutorialStep == 13 && action.Kind == DActionKind.FreeAttack && action.ActorId == "mage")
                TutorialStep = 14;
            else if (TutorialStep == 14 && action.Kind == DActionKind.FreeAttack && action.ActorId == "archer")
                TutorialStep = 15;
            else if (TutorialStep == 15 && action.Kind == DActionKind.FreeMove && action.ActorId == "archer")
                TutorialStep = 16;
            else if (TutorialStep == 16 && (playedKind == DCard.CrossPincer || plan.TriggeredAct3Transition))
            {
                TutorialStep = 0;
                SelectedUnitId = "vanguard";
                InspectedUnitId = "vanguard";
                TopBannerHint = "教学完成！全部遮罩已撤除 — 用刚抽到的牌和战技自由解决 2 名追兵吧！";
                return;
            }

            SyncTutorialBanner();
        }

        public void AdvanceTutorialIntroStep()
        {
            if (Busy || TutorialStep <= 0) return;
            DualTrackCopy.TutorialBeat(TutorialStep, out _, out _, out _, out bool isIntro);
            if (!isIntro) return;
            TutorialStep++;
            if (TutorialStep == 4)
            {
                SelectedUnitId = null;
                InspectedUnitId = "vanguard";
            }
            SyncTutorialBanner();
            RefreshAllVisuals();
        }

        public void AdvanceIntroStep1() => AdvanceTutorialIntroStep();

        public void RequestSkipTutorial()
        {
            if (TutorialStep <= 0 || Busy) return;
            TutorialModalConfirmSkip = true;
            Hud?.Render();
        }

        public void CancelSkipTutorial()
        {
            TutorialModalConfirmSkip = false;
            Hud?.Render();
        }

        public void ConfirmSkipTutorial()
        {
            TutorialModalConfirmSkip = false;
            TutorialStep = 0;
            if (State != null && State.Stage == 1 && State.Act == 1)
                DualTrackCampaign.AdvanceStage1ToAct2(State);
            PreviewOverlay?.ClearFlankHintCells();
            TopBannerHint = "已进入自由战斗！点队员免费移动与攻击，或直接拖牌进棋盘打连招！";
            var firstAlly = State?.Units.FirstOrDefault(u => u.Player && u.Alive);
            if (firstAlly != null) SelectUnitInternal(firstAlly.Id);
            RefreshAllVisuals();
        }

        public void FinishStep11Tutorial()
        {
            TutorialStep = 0;
            PreviewOverlay?.ClearFlankHintCells();
            SelectUnitInternal("vanguard");
            TopBannerHint = "自由练手时间：尽情用刚抽到的牌和招牌战技清掉最后 2 名追兵吧！";
            RefreshAllVisuals();
        }

        // ===================== UNIT & BOARD INTERACTION =====================

        public void SelectPartyUnit(string unitId)
        {
            if (!CanAct || State.Phase == DPhase.DiscardingForCard) return;
            var u = State.FindUnit(unitId);
            if (u == null || !u.Alive) return;

            if (ActiveCard != null && !IsDraggingCard)
            {
                OnBoardCellClicked(u.Position);
                return;
            }

            if (!TutorialAllowsUnitSelect(unitId)) return;
            SelectUnitInternal(unitId);
            RefreshHudAndSelection();
        }

        public DAttackMode GetAttackModeForUnit(string unitId)
        {
            if (State == null || string.IsNullOrEmpty(unitId)) return DAttackMode.Skill;
            var u = State.FindUnit(unitId);
            if (u == null) return DAttackMode.Skill;
            var req = unitAttackModes.TryGetValue(unitId, out var saved) ? saved : DAttackMode.Skill;
            return DualTrackRules.ResolveAttackMode(u, req, State);
        }

        public void SetSelectedAttackMode(DAttackMode mode)
        {
            if (!CanAct || State.Phase != DPhase.Player || ActiveCardId != null || IsDraggingCard || InEndTurnDiscardMode) return;
            if (TutorialStep > 0) return;
            var u = State.FindUnit(SelectedUnitId);
            if (u == null || !u.Alive || !u.Player || u.AttackUsed) return;

            // F10: Clicking already-active Mage Skill toggles Pure Aim Mode (even in Stage 1 free practice!)
            if (mode == DAttackMode.Skill && u.Role == DRole.Mage &&
                GetAttackModeForUnit(u.Id) == DAttackMode.Skill &&
                DualTrackRules.CanUseAttackMode(u, DAttackMode.Skill, State))
            {
                PureAimMode = !PureAimMode;
                ShowSelectedUnitRanges();
                if (hoveredCell.HasValue) UpdateHoverPreviewAtCell(hoveredCell.Value);
                else ClearLivePreview();
                TopBannerHint = PureAimMode
                    ? "术师已进入【纯瞄准态】：已临时隐藏脚印，点任意橙圈空地放【星火散射】（再点战技卡恢复走位）"
                    : "已退出纯瞄准态：点蓝格免费走，点橙圈放【战技 · 星火散射】";
                Hud?.Render();
                return;
            }

            if (!DualTrackRules.IsBasicAttackUnlocked(State)) return;
            if (!DualTrackRules.CanUseAttackMode(u, mode, State)) return;

            PureAimMode = false;
            unitAttackModes[u.Id] = mode;
            ShowSelectedUnitRanges();
            if (hoveredCell.HasValue) UpdateHoverPreviewAtCell(hoveredCell.Value);
            else ClearLivePreview();
            DualTrackCopy.HeroActionInfo(u.Role, mode, out string title, out _, out _, out _);
            TopBannerHint = u.Name + " 已切换为【" + title + "】（按 Tab 或点左下角切换）";
            Hud?.Render();
        }

        public void ToggleSelectedAttackMode()
        {
            var cur = SelectedAttackMode;
            SetSelectedAttackMode(cur == DAttackMode.Skill ? DAttackMode.Basic : DAttackMode.Skill);
        }

        void SelectUnitInternal(string unitId)
        {
            ResetActiveInput();
            PureAimMode = false;
            SelectedUnitId = unitId;
            InspectedUnitId = unitId;
            InspectedPropCell = null;
            ShowSelectedUnitRanges();
            var u = State.FindUnit(unitId);
            if (u != null && TutorialStep == 0)
            {
                DualTrackCopy.HeroActionInfo(u.Role, GetAttackModeForUnit(u.Id), out string actTitle, out _, out _, out _);
                string switchSuffix = DualTrackRules.IsBasicAttackUnlocked(State) ? "（左下角或 Tab 切招）" : "";
                TopBannerHint = u.Name + " 已选中：点蓝格免费走，点橙圈放【" + actTitle + "】" + switchSuffix;
            }
        }

        void ShowSelectedUnitRanges()
        {
            freeMoveCells.Clear();
            freeAttackCells.Clear();
            var u = State?.FindUnit(SelectedUnitId);
            if (u == null || !u.Alive || !u.Player)
            {
                Board?.ClearHighlights();
                PreviewOverlay?.ClearAttackableTargets();
                return;
            }

            if (u.MoveRemaining > 0 && !PureAimMode)
            {
                foreach (var kv in DualTrackRules.ReachablePaths(State, u, u.MoveRemaining))
                {
                    if ((TutorialStep == 4 || TutorialStep == 10) && kv.Key != new DPos(1, 3)) continue; // B4
                    if (TutorialStep == 12 && kv.Key != new DPos(2, 2)) continue; // C3
                    if (TutorialStep == 15 && kv.Key != new DPos(4, 2)) continue; // E3
                    if (TutorialStep != 0 && TutorialStep != 4 && TutorialStep != 10 && TutorialStep != 12 && TutorialStep != 15) continue;
                    freeMoveCells.Add(kv.Key);
                }
            }

            if (!u.AttackUsed)
            {
                var attackMode = GetAttackModeForUnit(u.Id);
                for (int y = 0; y < DState.BoardSize; y++)
                {
                    for (int x = 0; x < DState.BoardSize; x++)
                    {
                        var cell = new DPos(x, y);
                        var occupant = State.UnitAt(cell);
                        var testAct = new DAction
                        {
                            Kind = DActionKind.FreeAttack,
                            ActorId = u.Id,
                            TargetId = occupant != null && !occupant.Player ? occupant.Id : null,
                            TargetCell = cell,
                            AttackMode = attackMode
                        };
                        // F10: For Mage Starfire, show attack ring on enemies/barrels AND any splashable floor cell not shadowed by a move tile (or ALL cells in PureAimMode)!
                        if (u.Role == DRole.Mage && attackMode == DAttackMode.Skill && !PureAimMode && freeMoveCells.Contains(cell))
                            continue;
                        if (!TutorialAllowsFreeAction(testAct)) continue;
                        if (DualTrackRules.Plan(State, testAct).Valid)
                            freeAttackCells.Add(cell);
                    }
                }
            }

            Board?.ShowSharedBasicActions(
                freeMoveCells.Select(ToGrid),
                freeAttackCells.Select(ToGrid));

            // F20: Float crisp orange-red reticles above every attackable enemy or barrel!
            var reticleTargets = freeAttackCells.Where(c =>
            {
                var occ = State.UnitAt(c);
                return (occ != null && !occ.Player && occ.Alive) ||
                       State.BlockingPropAt(c)?.Kind == DPropKind.ExplosiveBarrel;
            });
            PreviewOverlay?.SetAttackableTargets(reticleTargets);
        }

        void OnBoardCellClicked(DPos cell)
        {
            if (!CanAct || State.Phase == DPhase.DiscardingForCard) return;

            // 1. Handling active card click targeting
            if (ActiveCard != null)
            {
                TryHandleCardCellClick(ActiveCard, cell);
                return;
            }

            var unitAtCell = State.UnitAt(cell);

            // 2. Clicking a friendly unit selects them
            if (unitAtCell != null && unitAtCell.Player)
            {
                SelectPartyUnit(unitAtCell.Id);
                return;
            }

            // 3. If a hero is selected, follow 100% consistent Move vs Attack priority (matching UpdateHoverPreviewAtCell!)
            var actor = State.FindUnit(SelectedUnitId);
            if (actor != null && actor.Alive && actor.Player)
            {
                if (!PureAimMode && freeMoveCells.Contains(cell) && unitAtCell == null && State.BlockingPropAt(cell) == null && actor.MoveRemaining > 0)
                {
                    var moveAct = new DAction { Kind = DActionKind.FreeMove, ActorId = actor.Id, TargetCell = cell };
                    if (TutorialAllowsFreeAction(moveAct))
                    {
                        var check = DualTrackRules.Plan(State, moveAct);
                        if (check.Valid)
                        {
                            CommitAction(moveAct);
                            return;
                        }
                    }
                }

                if (!actor.AttackUsed && freeAttackCells.Contains(cell))
                {
                    var atkAct = new DAction
                    {
                        Kind = DActionKind.FreeAttack,
                        ActorId = actor.Id,
                        TargetId = unitAtCell != null && !unitAtCell.Player ? unitAtCell.Id : null,
                        TargetCell = cell,
                        AttackMode = GetAttackModeForUnit(actor.Id)
                    };
                    if (TutorialAllowsFreeAction(atkAct))
                    {
                        var check = DualTrackRules.Plan(State, atkAct);
                        if (check.Valid)
                        {
                            CommitAction(atkAct);
                            return;
                        }
                    }
                }
            }

            // 4. Otherwise inspect clicked Enemy or Tactical Prop on the left Info Card WITHOUT losing current hero selection!
            if (TutorialStep == 0)
            {
                if (unitAtCell != null && !unitAtCell.Player)
                {
                    InspectedUnitId = unitAtCell.Id;
                    InspectedPropCell = null;
                    if (actor != null && actor.Alive && actor.Player && !actor.AttackUsed)
                    {
                        var probe = DualTrackRules.Plan(State, new DAction
                        {
                            Kind = DActionKind.FreeAttack,
                            ActorId = actor.Id,
                            TargetId = unitAtCell.Id,
                            TargetCell = cell,
                            AttackMode = GetAttackModeForUnit(actor.Id)
                        });
                        TopBannerHint = !string.IsNullOrEmpty(probe.Reason)
                            ? (actor.Name + " 暂无法攻击 " + unitAtCell.Name + "：" + probe.Reason + "（已保留当前选中）")
                            : ("正在查看：" + unitAtCell.Name + "（见左侧说明卡）");
                    }
                    else
                    {
                        TopBannerHint = "正在查看：" + unitAtCell.Name + "（见左侧说明卡）";
                    }
                    if (unitAtCell.Shield > 0 && State.Hand.Any(c => c.Kind == DCard.CrossPincer))
                        PreviewOverlay?.SetFlankHintCells(DualTrackRules.CrossPincerFlankHintCells(State, unitAtCell));
                    else
                        PreviewOverlay?.ClearFlankHintCells();
                    Hud?.Render();
                }
                else if (State.PropsAt(cell).Any())
                {
                    InspectedPropCell = cell;
                    TopBannerHint = "正在查看地形机关（见左侧说明卡）";
                    Hud?.Render();
                }
            }
        }

        void UpdateHoverPreviewAtCell(DPos cell)
        {
            ClearLivePreview();
            PreviewOverlay?.ClearEnemyThreatCells();
            if (!CanAct || State.Phase != DPhase.Player) return;

            if (ActiveCard != null)
            {
                var action = BuildCardActionForHover(ActiveCard, cell);
                if (action != null)
                {
                    var p = DualTrackRules.Plan(State, action);
                    if (p.Valid && TutorialAllowsCardCommit(ActiveCard, action))
                        ShowLivePreview(p);
                }
                return;
            }

            var occupant = State.UnitAt(cell);

            // F20: Hovering any alive enemy highlights their next-turn movement + attack threat range!
            if (TutorialStep == 0 && occupant != null && !occupant.Player && occupant.Alive)
                PreviewOverlay?.SetEnemyThreatCells(ComputeEnemyThreatCells(occupant));

            var actor = State.FindUnit(SelectedUnitId);
            if (actor == null || !actor.Alive || !actor.Player) return;

            if (occupant != null && occupant.Player) return;

            // F10: 100% consistent with OnBoardCellClicked! Move tile shows move preview unless in PureAimMode.
            if (!PureAimMode && actor.MoveRemaining > 0 && freeMoveCells.Contains(cell) && occupant == null && State.BlockingPropAt(cell) == null)
            {
                var mv = new DAction { Kind = DActionKind.FreeMove, ActorId = actor.Id, TargetCell = cell };
                if (TutorialAllowsFreeAction(mv))
                {
                    var p = DualTrackRules.Plan(State, mv);
                    if (p.Valid) { ShowLivePreview(p); return; }
                }
            }

            if (!actor.AttackUsed && freeAttackCells.Contains(cell))
            {
                var atk = new DAction
                {
                    Kind = DActionKind.FreeAttack,
                    ActorId = actor.Id,
                    TargetId = occupant != null && !occupant.Player ? occupant.Id : null,
                    TargetCell = cell,
                    AttackMode = GetAttackModeForUnit(actor.Id)
                };
                if (TutorialAllowsFreeAction(atk))
                {
                    var p = DualTrackRules.Plan(State, atk);
                    if (p.Valid) { ShowLivePreview(p); return; }
                }
            }
        }

        // ===================== ONE-STEP & TWO-STEP CARD INTERACTION =====================

        public bool IsCardPlayableNow(DCardInstance card)
        {
            if (State == null || card == null || State.HandHidden || State.Phase != DPhase.Player) return false;
            if (State.Energy < DualTrackRules.CardCost(card.Kind)) return false;

            var mode = DualTrackRules.TargetMode(card.Kind);
            switch (mode)
            {
                case DCardTargetMode.InstantField:
                    return true;
                case DCardTargetMode.EmptyCell:
                case DCardTargetMode.EmptyCellDir:
                    for (int y = 0; y < DState.BoardSize; y++)
                        for (int x = 0; x < DState.BoardSize; x++)
                            if (DualTrackRules.IsEmptyForSpawn(State, new DPos(x, y))) return true;
                    return false;
                case DCardTargetMode.AnyCell:
                    for (int y = 0; y < DState.BoardSize; y++)
                        for (int x = 0; x < DState.BoardSize; x++)
                            if (DualTrackRules.Plan(State, new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetCell = new DPos(x, y) }).Valid)
                                return true;
                    return false;
                case DCardTargetMode.AllySingle:
                    return State.Units.Any(u => u.Player && u.Alive && u.AttackUsed);
                case DCardTargetMode.AllySwapPair:
                    return State.Units.Count(u => u.Player && u.Alive) >= 2;
                case DCardTargetMode.EnemySingle:
                    return State.Units.Any(e => !e.Player && e.Alive &&
                        DualTrackRules.Plan(State, new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetId = e.Id }).Valid);
                case DCardTargetMode.EnemyPushDir:
                    return State.Units.Any(e => !e.Player && e.Alive);
                case DCardTargetMode.ObstacleToEnemy:
                    return State.Props.Any(pr => pr.Hp > 0 && (pr.Kind == DPropKind.NaturalRock || pr.Kind == DPropKind.StonePillar) &&
                        State.Units.Any(e => !e.Player && e.Alive && pr.Position.Distance(e.Position) <= 3));
                default:
                    return false;
            }
        }

        public bool DoesCardHaveGoldCombo(DCardInstance card)
        {
            if (State == null || card == null || State.Phase != DPhase.Player) return false;
            if (card.Kind == DCard.FieldWit)
                return State.HadCollisionOrStarburstThisRound;
            if (card.Kind == DCard.CrossPincer)
            {
                foreach (var e in State.Units.Where(u => !u.Player && u.Alive))
                {
                    var p = DualTrackRules.Plan(State, new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetId = e.Id });
                    if (p.Valid && p.FlankedBonus) return true;
                }
            }
            return false;
        }

        public void OnCardClicked(string cardId)
        {
            if (!CanAct) return;

            // Mandatory 1-card discard from FieldWit
            if (State.Phase == DPhase.DiscardingForCard)
            {
                CommitAction(new DAction { Kind = DActionKind.ChooseDiscard, CardId = cardId });
                return;
            }

            // Optional end-turn discard toggle
            if (InEndTurnDiscardMode)
            {
                if (!EndTurnDiscardIds.Add(cardId)) EndTurnDiscardIds.Remove(cardId);
                Hud?.Render();
                return;
            }

            if (ActiveCardId == cardId)
            {
                CancelActiveInput();
                return;
            }

            var card = State.Hand.FirstOrDefault(c => c.Id == cardId);
            if (card == null || !TutorialAllowsCard(card) || !IsCardPlayableNow(card)) return;

            if (DualTrackRules.TargetMode(card.Kind) == DCardTargetMode.InstantField)
            {
                CommitAction(new DAction { Kind = DActionKind.PlayCard, CardId = card.Id });
                return;
            }

            ActivateCardTargeting(card, dragging: false);
        }

        public void OnCardBeginDrag(string cardId)
        {
            if (!CanAct || State.Phase != DPhase.Player || InEndTurnDiscardMode) return;
            var card = State.Hand.FirstOrDefault(c => c.Id == cardId);
            if (card == null || !TutorialAllowsCard(card) || !IsCardPlayableNow(card)) return;

            ActivateCardTargeting(card, dragging: true);
        }

        void ActivateCardTargeting(DCardInstance card, bool dragging)
        {
            ResetActiveInput(keepHandDrag: dragging);
            ActiveCardId = card.Id;
            IsDraggingCard = dragging;
            InputStep = DualInputStep.CardFirstTarget;
            ComputeValidTargetsForStep1(card);
            Board?.ShowHighlights(validCardCells.Select(ToGrid));
            Board?.ShowExecutors(highlightedAllies);
            if (card.Kind == DCard.CrossPincer)
            {
                var flankHints = new List<DPos>();
                foreach (var enemy in State.Units.Where(u => !u.Player && u.Alive).OrderByDescending(u => u.Shield))
                {
                    flankHints.AddRange(DualTrackRules.CrossPincerFlankHintCells(State, enemy));
                    if (flankHints.Count > 0) break;
                }
                PreviewOverlay?.SetFlankHintCells(flankHints);
            }
            TopBannerHint = "出牌「" + DualTrackCopy.CardName(card.Kind) + "」：" + Step1Prompt(card.Kind);
            Hud?.Render();
        }

        static string Step1Prompt(DCard kind)
        {
            switch (kind)
            {
                case DCard.RaisePillar: return "拖向或点击高亮空地升起石柱";
                case DCard.DropBarrel: return "拖向或点击高亮空地投下爆裂桶";
                case DCard.GravityPull: return "拖向或点击目标中心格拉扯周围敌人";
                case DCard.SwapPlaces: return "先选第 1 名队员，再点第 2 名队员互换位置";
                case DCard.Shockwave: return "先选一名敌人，再点相邻格决定推向哪边";
                case DCard.TacticalEncore: return "拖给已攻击过的队员，立即重置其攻击";
                case DCard.FieldWit: return "拖入战场松手即可抽 2 张牌";
                case DCard.CrossPincer: return "拖向高亮敌人发动全队围攻";
                case DCard.BoulderToss: return "先选一块巨石或石柱，再点 3 格内敌人砸过去";
                case DCard.WindPad: return "先选空地，再点相邻格指定吹风方向";
                default: return "请选择目标";
            }
        }

        void ComputeValidTargetsForStep1(DCardInstance card)
        {
            validCardCells.Clear();
            highlightedAllies.Clear();
            var mode = DualTrackRules.TargetMode(card.Kind);

            for (int y = 0; y < DState.BoardSize; y++)
            {
                for (int x = 0; x < DState.BoardSize; x++)
                {
                    var c = new DPos(x, y);
                    if (TutorialStep == 3 && card.Kind == DCard.RaisePillar && c != new DPos(1, 1))
                        continue;
                    if (TutorialStep == 10 && card.Kind == DCard.CrossPincer && c != new DPos(3, 2))
                        continue;

                    switch (mode)
                    {
                        case DCardTargetMode.EmptyCell:
                        case DCardTargetMode.EmptyCellDir:
                            if (DualTrackRules.IsEmptyForSpawn(State, c)) validCardCells.Add(c);
                            break;
                        case DCardTargetMode.AnyCell:
                            if (DualTrackRules.Plan(State, new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetCell = c }).Valid)
                                validCardCells.Add(c);
                            break;
                        case DCardTargetMode.AllySingle:
                        {
                            var u = State.UnitAt(c);
                            if (u != null && u.Player && u.AttackUsed) { validCardCells.Add(c); highlightedAllies.Add(u.Id); }
                            break;
                        }
                        case DCardTargetMode.AllySwapPair:
                        {
                            var u = State.UnitAt(c);
                            if (u != null && u.Player) { validCardCells.Add(c); highlightedAllies.Add(u.Id); }
                            break;
                        }
                        case DCardTargetMode.EnemySingle:
                        {
                            var u = State.UnitAt(c);
                            if (u != null && !u.Player && DualTrackRules.Plan(State, new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetId = u.Id }).Valid)
                                validCardCells.Add(c);
                            break;
                        }
                        case DCardTargetMode.EnemyPushDir:
                        {
                            var u = State.UnitAt(c);
                            if (u != null && !u.Player) validCardCells.Add(c);
                            break;
                        }
                        case DCardTargetMode.ObstacleToEnemy:
                        {
                            var pr = State.BlockingPropAt(c);
                            if (pr != null && (pr.Kind == DPropKind.NaturalRock || pr.Kind == DPropKind.StonePillar) &&
                                State.Units.Any(e => !e.Player && e.Alive && c.Distance(e.Position) <= 3))
                                validCardCells.Add(c);
                            break;
                        }
                    }
                }
            }
        }

        void ComputeValidTargetsForStep2(DCardInstance card)
        {
            validCardCells.Clear();
            highlightedAllies.Clear();
            var mode = DualTrackRules.TargetMode(card.Kind);

            if (mode == DCardTargetMode.AllySwapPair)
            {
                foreach (var u in State.Units.Where(x => x.Player && x.Alive && x.Id != firstStepUnitId))
                {
                    validCardCells.Add(u.Position);
                    highlightedAllies.Add(u.Id);
                }
            }
            else if (mode == DCardTargetMode.EnemyPushDir && !string.IsNullOrEmpty(firstStepUnitId))
            {
                var enemy = State.FindUnit(firstStepUnitId);
                if (enemy != null)
                {
                    foreach (var n in DualTrackRules.Neighbors(enemy.Position))
                        validCardCells.Add(n); // Note: even out-of-bounds or wall neighbors can be clicked if inside board; keep inside 7x7 cells!
                    validCardCells.RemoveWhere(p => !DualTrackRules.Inside(p));
                }
            }
            else if (mode == DCardTargetMode.ObstacleToEnemy && firstStepCell.HasValue)
            {
                foreach (var e in State.Units.Where(x => !x.Player && x.Alive && firstStepCell.Value.Distance(x.Position) <= 3))
                    validCardCells.Add(e.Position);
            }
            else if (mode == DCardTargetMode.EmptyCellDir && firstStepCell.HasValue)
            {
                foreach (var n in DualTrackRules.Neighbors(firstStepCell.Value).Where(DualTrackRules.Inside))
                    validCardCells.Add(n);
            }
        }

        DAction BuildCardActionForHover(DCardInstance card, DPos cell)
        {
            var mode = DualTrackRules.TargetMode(card.Kind);
            if (InputStep == DualInputStep.CardFirstTarget)
            {
                if (!validCardCells.Contains(cell)) return null;
                switch (mode)
                {
                    case DCardTargetMode.EmptyCell:
                    case DCardTargetMode.AnyCell:
                        return new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetCell = cell };
                    case DCardTargetMode.AllySingle:
                        return new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetId = State.UnitAt(cell)?.Id };
                    case DCardTargetMode.EnemySingle:
                        return new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetId = State.UnitAt(cell)?.Id };
                    default:
                        return null;
                }
            }

            if (InputStep == DualInputStep.CardSecondTarget && validCardCells.Contains(cell))
            {
                switch (mode)
                {
                    case DCardTargetMode.AllySwapPair:
                        return new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, ActorId = firstStepUnitId, TargetId = State.UnitAt(cell)?.Id };
                    case DCardTargetMode.EnemyPushDir:
                        return new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetId = firstStepUnitId, SecondaryCell = cell };
                    case DCardTargetMode.ObstacleToEnemy:
                        return new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetCell = firstStepCell, TargetId = State.UnitAt(cell)?.Id };
                    case DCardTargetMode.EmptyCellDir:
                        return new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetCell = firstStepCell, SecondaryCell = cell };
                }
            }
            return null;
        }

        public bool CanCardDropAtScreen(Vector2 screenPos)
        {
            if (!CanAct || ActiveCard == null || !IsDraggingCard) return false;
            var card = ActiveCard;
            var mode = DualTrackRules.TargetMode(card.Kind);

            // InstantField: drop anywhere above hand strip!
            if (mode == DCardTargetMode.InstantField)
            {
                bool aboveHand = screenPos.y > Screen.height * .24f;
                if (aboveHand)
                {
                    var p = DualTrackRules.Plan(State, new DAction { Kind = DActionKind.PlayCard, CardId = card.Id });
                    ShowLivePreview(p);
                    DragGhostSummary = "松手立即抽 2 张牌！";
                }
                else
                {
                    ClearLivePreview();
                    DragGhostSummary = "拖入上方战场松手释放";
                }
                return aboveHand;
            }

            // Check party portrait drop for Ally cards
            string partyId = Hud?.PartyUnitAtScreen(screenPos);
            if (!string.IsNullOrEmpty(partyId) && highlightedAllies.Contains(partyId))
            {
                var ally = State.FindUnit(partyId);
                if (mode == DCardTargetMode.AllySingle)
                {
                    var p = DualTrackRules.Plan(State, new DAction { Kind = DActionKind.PlayCard, CardId = card.Id, TargetId = partyId });
                    ShowLivePreview(p);
                    DragGhostSummary = "松手重置 " + ally.Name + " 的攻击！";
                    return p.Valid;
                }
                if (mode == DCardTargetMode.AllySwapPair)
                {
                    DragGhostSummary = "松手选定 " + ally.Name + "，再点第 2 名队员";
                    return true;
                }
            }

            if (IsPointerOverBlockingUi(screenPos, out _))
            {
                ClearLivePreview();
                DragGhostSummary = Step1Prompt(card.Kind);
                return false;
            }

            if (!TryPickBoardCell(screenPos, out DPos cell) || !validCardCells.Contains(cell))
            {
                ClearLivePreview();
                DragGhostSummary = Step1Prompt(card.Kind);
                return false;
            }

            var hoverAct = BuildCardActionForHover(card, cell);
            if (hoverAct != null)
            {
                var p = DualTrackRules.Plan(State, hoverAct);
                if (p.Valid && TutorialAllowsCardCommit(card, hoverAct))
                {
                    ShowLivePreview(p);
                    DragGhostSummary = "松手释放 → " + cell.Coord;
                    return true;
                }
            }

            // Two-step cards: valid first target!
            DragGhostSummary = "松手锁定 " + cell.Coord + "，下一步选方向/目标";
            return true;
        }

        public void OnCardDroppedAtScreen(Vector2 screenPos)
        {
            if (!IsDraggingCard || ActiveCard == null) return;
            IsDraggingCard = false;
            ignoreClickFrame = Time.frameCount;
            var card = ActiveCard;
            var mode = DualTrackRules.TargetMode(card.Kind);

            if (mode == DCardTargetMode.InstantField)
            {
                if (screenPos.y > Screen.height * .24f)
                {
                    CommitAction(new DAction { Kind = DActionKind.PlayCard, CardId = card.Id });
                    return;
                }
                CancelActiveInput();
                return;
            }

            string partyId = Hud?.PartyUnitAtScreen(screenPos);
            if (!string.IsNullOrEmpty(partyId) && highlightedAllies.Contains(partyId))
            {
                var ally = State.FindUnit(partyId);
                if (ally != null)
                {
                    TryHandleCardCellClick(card, ally.Position);
                    return;
                }
            }

            if (!IsPointerOverBlockingUi(screenPos, out _) && TryPickBoardCell(screenPos, out DPos cell) && validCardCells.Contains(cell))
            {
                TryHandleCardCellClick(card, cell);
                return;
            }

            CancelActiveInput();
        }

        public void OnCardDragCancelled()
        {
            if (InputStep == DualInputStep.CardSecondTarget) return;
            CancelActiveInput();
        }

        void TryHandleCardCellClick(DCardInstance card, DPos cell)
        {
            var mode = DualTrackRules.TargetMode(card.Kind);

            if (InputStep == DualInputStep.CardFirstTarget)
            {
                if (!validCardCells.Contains(cell)) return;

                // One-step direct execution modes!
                var oneStep = BuildCardActionForHover(card, cell);
                if (oneStep != null)
                {
                    if (TutorialAllowsCardCommit(card, oneStep))
                        CommitAction(oneStep);
                    return;
                }

                // Transition to Step 2 for two-step cards!
                firstStepCell = cell;
                firstStepUnitId = State.UnitAt(cell)?.Id;
                InputStep = DualInputStep.CardSecondTarget;
                ComputeValidTargetsForStep2(card);
                Board?.ShowHighlights(validCardCells.Select(ToGrid));
                Board?.ShowExecutors(highlightedAllies);
                TopBannerHint = mode == DCardTargetMode.AllySwapPair ? "移形换影：请点击要互换位置的第 2 名队员"
                    : mode == DCardTargetMode.EnemyPushDir ? "冲击气浪：请点击敌人相邻的高亮格决定推向哪边"
                    : mode == DCardTargetMode.ObstacleToEnemy ? "搬山投掷：请点击 3 格内的高亮敌人砸过去！"
                    : "弹射风场：请点击相邻高亮格指定吹风方向";
                Hud?.Render();
                return;
            }

            if (InputStep == DualInputStep.CardSecondTarget && validCardCells.Contains(cell))
            {
                var twoStep = BuildCardActionForHover(card, cell);
                if (twoStep != null)
                    CommitAction(twoStep);
            }
        }

        public void CancelActiveInput()
        {
            if (Busy || State == null || State.Phase == DPhase.DiscardingForCard) return;
            ResetActiveInput();
            ShowSelectedUnitRanges();
            if (TutorialStep > 0) SyncTutorialBanner();
            else TopBannerHint = "已取消选择（未消耗能量或手牌）";
            RefreshHudAndSelection();
        }

        void ResetActiveInput(bool keepHandDrag = false)
        {
            InputStep = DualInputStep.Idle;
            ActiveCardId = null;
            IsDraggingCard = false;
            PureAimMode = false;
            firstStepUnitId = null;
            firstStepCell = null;
            hoveredCell = null;
            EndTurnDiscardIds.Clear();
            validCardCells.Clear();
            highlightedAllies.Clear();
            ClearLivePreview();
            PreviewOverlay?.ClearFlankHintCells();
            PreviewOverlay?.ClearAttackableTargets();
            PreviewOverlay?.ClearEnemyThreatCells();
            if (!keepHandDrag) Hud?.CancelDragVisuals();
            Board?.ShowExecutors(null);
        }

        List<DPos> ComputeEnemyThreatCells(DUnit enemy)
        {
            var result = new HashSet<DPos>();
            if (State == null || enemy == null || !enemy.Alive) return new List<DPos>();
            int moveRange = DualTrackRules.MoveRange(enemy);
            int atkRange = DualTrackRules.WeaponRange(enemy);
            var standCells = new List<DPos> { enemy.Position };
            foreach (var kv in DualTrackRules.ReachablePaths(State, enemy, moveRange))
                standCells.Add(kv.Key);

            foreach (var from in standCells)
            {
                for (int dy = -atkRange; dy <= atkRange; dy++)
                {
                    for (int dx = -atkRange; dx <= atkRange; dx++)
                    {
                        int d = System.Math.Abs(dx) + System.Math.Abs(dy);
                        if (d == 0 || d > atkRange) continue;
                        var target = from.Offset(dx, dy);
                        if (!DualTrackRules.Inside(target)) continue;
                        if (DualTrackRules.HasSight(State, from, target))
                            result.Add(target);
                    }
                }
            }
            return result.ToList();
        }

        void ShowLivePreview(DPlan plan)
        {
            LivePreview = plan;
            PreviewOverlay?.ShowPlan(State, plan);
            Hud?.Render();
        }

        void ClearLivePreview()
        {
            bool had = LivePreview != null;
            LivePreview = null;
            PreviewOverlay?.Hide();
            if (had) Hud?.Render();
        }

        // ===================== COMMIT & DOMINO CHAIN ANIMATIONS =====================

        bool CommitAction(DAction action)
        {
            DCard? playedCardKind = null;
            if (action.Kind == DActionKind.PlayCard)
                playedCardKind = State.Hand.FirstOrDefault(c => c.Id == action.CardId)?.Kind;

            var before = State.Clone();
            var plan = DualTrackRules.Apply(State, action);
            if (!plan.Valid)
            {
                TopBannerHint = plan.Reason;
                Hud?.Render();
                return false;
            }

            ResetActiveInput();
            AdvanceTutorialAfterAction(action, plan, playedCardKind);
            if (TutorialStep == 0 && !string.IsNullOrEmpty(plan.Summary))
                TopBannerHint = plan.Summary;

            if (Board == null)
            {
                RefreshAllVisuals();
                return true;
            }

            StartCoroutine(PlayActionSequence(before, plan, action, playedCardKind));
            return true;
        }

        IEnumerator PlayActionSequence(DState before, DPlan plan, DAction action, DCard? playedCardKind)
        {
            Busy = true;
            Board.ClearHighlights();
            Board.ShowIntent(null);
            Hud?.Render();

            PlaySfx(0, .38f);

            // Beat 1: Movement or Swap animation
            foreach (var ev in plan.Events.Where(e => e.Kind == DEventKind.Move))
            {
                var uv = FindUnitView(ev.ActorId);
                if (uv != null)
                {
                    if (plan.Path != null && plan.Path.Count > 1 && action.Kind == DActionKind.FreeMove)
                    {
                        foreach (var step in plan.Path.Skip(1))
                            yield return uv.AnimateMove(Board.World(ToGrid(step)));
                    }
                    else
                    {
                        yield return FastSlide(uv.transform, Board.World(ToGrid(ev.To)), .13f);
                    }
                }
            }

            // Beat 2: CrossPincer Cut-in + Shield Shatter + Role-Specific Attack VFX (F24)
            if (playedCardKind == DCard.CrossPincer && (plan.FlankedBonus || plan.ShieldBroken > 0))
            {
                PlaySfx(0, .62f);
                if (Hud != null)
                    yield return Hud.PlayCrossPincerCutIn(plan.ShieldBroken);
                var firstAtk = plan.Events.FirstOrDefault(e => e.Kind == DEventKind.Attack);
                DPos shatterCell = firstAtk != null ? firstAtk.To : (action.TargetCell ?? new DPos(3, 2));
                if (PropView != null)
                    yield return PropView.PlayShieldShatterVfx(shatterCell, plan.ShieldBroken);
            }

            foreach (var ev in plan.Events.Where(e => e.Kind == DEventKind.Attack))
            {
                var actorView = FindUnitView(ev.ActorId);
                var targetView = FindUnitView(ev.TargetId);
                var actorUnit = before.FindUnit(ev.ActorId);
                DRole actorRole = actorUnit != null ? actorUnit.Role : DRole.Vanguard;
                DAttackMode atkMode = action.Kind == DActionKind.FreeAttack ? action.AttackMode : DAttackMode.Skill;
                if (actorView != null && targetView != null)
                    yield return actorView.AnimateAction(targetView, true, false);
                if (PropView != null)
                {
                    yield return PropView.PlayRoleAttackVfx(actorRole, atkMode, ev.From, ev.To);
                    yield return PropView.PlayImpactBurst(ev.To, new Color(1f, .64f, .24f), "-" + ev.Amount, .42f, shakeCamera: false);
                }
            }

            // Beat 3: Domino Chain! Fast slide, Collisions, StarExplosions, BarrelExplosions, Prop pop-ins & Energy orbs!
            foreach (var ev in plan.Events)
            {
                switch (ev.Kind)
                {
                    case DEventKind.Displace:
                    {
                        var uv = FindUnitView(ev.ActorId);
                        if (uv != null)
                            yield return FastSlide(uv.transform, Board.World(ToGrid(ev.To)), .09f);
                        break;
                    }
                    case DEventKind.Collision:
                    {
                        var uv = FindUnitView(ev.ActorId);
                        DPos hitCell = DualTrackRules.Inside(ev.To) ? ev.To : ev.From;
                        if (uv != null)
                        {
                            Vector3 orig = uv.transform.position;
                            Vector3 bump = Vector3.Lerp(orig, Board.World(ToGrid(hitCell)), .42f);
                            yield return FastSlide(uv.transform, bump, .05f);
                            yield return FastSlide(uv.transform, orig, .05f);
                        }
                        PlaySfx(0, .55f);
                        if (PropView != null)
                            yield return PropView.PlayImpactBurst(hitCell, new Color(1f, .42f, .18f), "碰撞 -" + ev.Amount, .68f, shakeCamera: true);
                        yield return new WaitForSeconds(.06f);
                        break;
                    }
                    case DEventKind.StarExplosion:
                    {
                        PlaySfx(0, .5f);
                        if (PropView != null)
                            yield return PropView.PlayImpactBurst(ev.To, new Color(.78f, .44f, 1f), "星爆 -2", .95f, shakeCamera: true);
                        yield return new WaitForSeconds(.08f);
                        break;
                    }
                    case DEventKind.BarrelExplosion:
                    {
                        PlaySfx(0, .65f);
                        if (PropView != null)
                            yield return PropView.PlayImpactBurst(ev.To, new Color(1f, .30f, .14f), "爆裂 -" + ev.Amount + "!", 1.05f, shakeCamera: true);
                        yield return new WaitForSeconds(.08f);
                        break;
                    }
                    case DEventKind.PropSpawned:
                    {
                        PropView?.SyncProps(State);
                        if (PropView != null)
                            yield return PropView.AnimatePopIn(ev.To);
                        break;
                    }
                    case DEventKind.EnergyGain:
                    {
                        DPos originCell = DualTrackRules.Inside(ev.To) ? ev.To : new DPos(3, 3);
                        if (Hud != null)
                            StartCoroutine(Hud.PlayEnergyFlyOrb(Board.World(ToGrid(originCell)) + Vector3.up * .7f, ev.Amount));
                        break;
                    }
                    case DEventKind.WaveArrived:
                    {
                        TopBannerHint = ev.Label;
                        break;
                    }
                }
            }

            int drawnCount = plan.Events.Count(e => e.Kind == DEventKind.CardDrawn);
            if (drawnCount > 0 && Hud != null && !State.HandHidden)
                StartCoroutine(Hud.PlayCardDrawEffect(drawnCount));

            Busy = false;

            // Keep convenience selection during same-unit continuations; Steps 4/13/14 let players hand-select/switch heroes (F23)!
            if (TutorialStep == 5 || TutorialStep == 10 || TutorialStep == 11 || TutorialStep == 12)
            {
                SelectedUnitId = "vanguard";
                InspectedUnitId = "vanguard";
            }
            else if (TutorialStep == 13 || TutorialStep == 14)
            {
                // Intentionally do NOT auto-switch to Mage/Archer so the player learns hero switching hands-on
            }
            else if (TutorialStep == 15)
            {
                SelectedUnitId = "archer";
                InspectedUnitId = "archer";
                PreviewOverlay?.SetFlankHintCells(new[] { new DPos(4, 2) });
            }
            else if (TutorialStep == 16)
            {
                SelectedUnitId = null;
                PreviewOverlay?.ClearFlankHintCells();
            }
            else if (TutorialStep == 0 && plan.TriggeredAct3Transition)
            {
                PreviewOverlay?.ClearFlankHintCells();
                SelectedUnitId = "vanguard";
                InspectedUnitId = "vanguard";
            }
            else
            {
                var cur = State.FindUnit(SelectedUnitId);
                if (cur == null || !cur.Alive)
                    SelectedUnitId = State.Units.FirstOrDefault(u => u.Player && u.Alive)?.Id;
            }

            RefreshAllVisuals();
        }

        static IEnumerator FastSlide(Transform tr, Vector3 dest, float duration)
        {
            if (tr == null) yield break;
            Vector3 start = tr.position;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (tr == null) yield break;
                tr.position = Vector3.Lerp(start, dest, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            if (tr != null) tr.position = dest;
        }

        // ===================== END TURN & ENEMY PHASE =====================

        public void OnEndTurnClicked()
        {
            if (!CanAct || State.Phase != DPhase.Player || !TutorialAllowsEndTurn) return;

            if (!InEndTurnDiscardMode && State.Hand.Count > DState.HandCap)
            {
                ResetActiveInput();
                InputStep = DualInputStep.EndTurnDiscard;
                TopBannerHint = "手牌超过 6 张上限：请点击要弃掉的牌，再点右侧确认结束回合";
                Hud?.Render();
                return;
            }

            int remainAfterDiscard = State.Hand.Count - EndTurnDiscardIds.Count;
            if (remainAfterDiscard > DState.HandCap)
            {
                TopBannerHint = "还需至少再勾选 " + (remainAfterDiscard - DState.HandCap) + " 张牌弃置（上限 6 张）";
                Hud?.Render();
                return;
            }

            var plan = DualTrackRules.EndTurn(State, EndTurnDiscardIds);
            if (!plan.Valid)
            {
                TopBannerHint = plan.Reason;
                Hud?.Render();
                return;
            }

            ResetActiveInput();
            if (Board == null)
            {
                State = plan.After;
                RefreshAllVisuals();
                return;
            }
            StartCoroutine(PlayEnemyTurnSequence(plan));
        }

        IEnumerator PlayEnemyTurnSequence(DPlan endPlan)
        {
            Busy = true;
            Board.ClearHighlights();
            Board.ShowIntent(null);
            State.Phase = DPhase.Enemy;
            TopBannerHint = "敌方行动阶段...";
            Hud?.Render();
            yield return new WaitForSeconds(.25f);

            foreach (var step in endPlan.EnemySteps)
            {
                State = step.Before.Clone();
                State.Phase = DPhase.Enemy;
                RefreshBoardAndProps();
                TopBannerHint = step.Summary;
                Hud?.Render();

                var enemyView = FindUnitView(step.ActorId);
                if (enemyView != null && step.MovePath.Count > 1)
                {
                    foreach (var p in step.MovePath.Skip(1))
                        yield return enemyView.AnimateMove(Board.World(ToGrid(p)));
                }
                if (enemyView != null && step.AttackCell.HasValue)
                {
                    PlaySfx(0, .35f);
                    var enemyUnit = step.Before.FindUnit(step.ActorId);
                    DRole enemyRole = enemyUnit != null ? enemyUnit.Role : DRole.Patrol;
                    DPos enemyFrom = step.MovePath.Count > 0 ? step.MovePath[step.MovePath.Count - 1] : (enemyUnit != null ? enemyUnit.Position : step.AttackCell.Value);
                    if (PropView != null)
                    {
                        yield return PropView.PlayRoleAttackVfx(enemyRole, DAttackMode.Skill, enemyFrom, step.AttackCell.Value);
                        yield return PropView.PlayImpactBurst(step.AttackCell.Value, new Color(1f, .35f, .25f), null, .45f, shakeCamera: false);
                    }
                }

                State = step.After.Clone();
                State.Phase = DPhase.Enemy;
                RefreshBoardAndProps();
                Hud?.Render();
                yield return new WaitForSeconds(.18f);
            }

            State = endPlan.After;
            Busy = false;
            unitAttackModes.Clear();
            if (State.Phase == DPhase.Player && !State.HandHidden && Hud != null)
                StartCoroutine(Hud.PlayCardDrawEffect(2));
            var aliveAlly = State.FindUnit(SelectedUnitId);
            if (aliveAlly == null || !aliveAlly.Alive)
                SelectedUnitId = State.Units.FirstOrDefault(u => u.Player && u.Alive)?.Id;
            InspectedUnitId = SelectedUnitId;
            TopBannerHint = State.Phase == DPhase.Player
                ? ("第 " + State.Round + " 回合：全员免费行动刷新，能量 +1，新抽 2 张牌！")
                : DualTrackCopy.StageSubtitle(State);
            RefreshAllVisuals();
        }

        // ===================== VISUAL SYNC HELPERS =====================

        void RefreshAllVisuals()
        {
            RefreshBoardAndProps();
            if (ActiveCard != null)
            {
                Board?.ShowHighlights(validCardCells.Select(ToGrid));
                Board?.ShowExecutors(highlightedAllies);
            }
            else
            {
                ShowSelectedUnitRanges();
            }
            RefreshHudAndSelection();
        }

        void RefreshBoardAndProps()
        {
            if (Board == null || State == null) return;
            var visual = DualTrackVisualAdapter.ToBattleState(State);
            if (renderedStage != State.Stage)
            {
                Board.CampaignTerrainAtlas = Resources.Load<Texture2D>("CampaignPaintedTerrain");
                Board.ShowPersonalAp = false;
                Board.ShowEnemyHpValue = true;
                Board.Initialize(visual, ViewCamera);
                renderedStage = State.Stage;
                ApplyStageSceneryAndBackdrop(State.Stage);
            }
            else
            {
                Board.Refresh(visual);
            }

            PropView?.SyncProps(State);
            Board.ShowIntent(DualTrackVisualAdapter.ToIntentPlan(State));
        }

        void ApplyStageSceneryAndBackdrop(int stage)
        {
            if (Board == null) return;
            if (scenery == null)
            {
                scenery = Board.GetComponent<SharedCampaignScenery>();
                if (scenery == null) scenery = Board.gameObject.AddComponent<SharedCampaignScenery>();
            }
            scenery.Refresh(new SState { Stage = Mathf.Clamp(stage, 1, 3) }, p => Board.World(new GridPos(p.X, p.Y)));

            if (ViewCamera != null && CampaignLandscapes != null && CampaignLandscapes.Length > 0)
            {
                int idx = Mathf.Clamp(stage - 1, 0, CampaignLandscapes.Length - 1);
                var backdrop = ViewCamera.GetComponentInChildren<ScenicBackdrop>();
                var rend = backdrop == null ? null : backdrop.GetComponent<Renderer>();
                if (rend != null && CampaignLandscapes[idx] != null)
                {
                    var block = new MaterialPropertyBlock();
                    rend.GetPropertyBlock(block);
                    block.SetTexture("_BaseMap", CampaignLandscapes[idx]);
                    rend.SetPropertyBlock(block);
                }
            }
        }

        void RefreshHudAndSelection()
        {
            Board?.Select(SelectedUnitId);
            Hud?.Render();
        }

        UnitView FindUnitView(string unitId)
        {
            if (Board == null || string.IsNullOrEmpty(unitId)) return null;
            return Board.GetComponentsInChildren<UnitView>().FirstOrDefault(v => v.UnitId == unitId);
        }

        void PlaySfx(int index, float volume)
        {
            if (audioSource != null && SoundClips != null && index >= 0 && index < SoundClips.Length && SoundClips[index] != null)
                audioSource.PlayOneShot(SoundClips[index], volume);
        }

        static GridPos ToGrid(DPos p) => new GridPos(p.X, p.Y);
    }
}
