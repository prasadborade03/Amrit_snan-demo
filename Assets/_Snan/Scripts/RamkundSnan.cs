using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR;
using TMPro;
using Snan.Core;
using Snan.Ritual;
using Snan.Player;
using Snan.UI;
using Snan.Water;

public sealed class RamkundSnan : MonoBehaviour
{
    [SerializeField] FloatingOffering diyaPrefab;
    RitualDirector director;
    MantraPlayer music;
    UIManager ui;
    Transform hud, left, right, holder;
    Transform table;
    FloatingOffering[] lamps = new FloatingOffering[3];
    FloatingOffering held;
    int slot;
    bool leftGrip, rightGrip, started;
    TMP_Text instructions, history;
    PrebakedTextRenderer instructionRenderer, historyRenderer;
    Button sound;
    TMP_Text tooltip;
    Button returnToGhat;
    TMP_Text returnLabel;
    string lastHint;
    float offeringFeedbackUntil;

    void Start()
    {
        director = GetComponent<RitualDirector>();
        music = GetComponent<MantraPlayer>();
        music.LoopMusic = true;
        ui = FindAnyObjectByType<UIManager>();
        ui.KeepDesktopCursorVisible=true;
        foreach(var flat in FindObjectsByType<FlatPlayerController>(FindObjectsInactive.Include))
            flat.KeepCursorVisible=true;
        hud = ui.Hud.transform;
        var rigs = gameObject.scene.GetRootGameObjects();
        foreach (var rig in rigs)
            if (rig.name == "SnanXRRig")
                foreach (Transform t in rig.GetComponentsInChildren<Transform>(true))
                    if (t.name == "LeftHand" || t.name == "RightHand")
                    {
                        bool isLeft = t.name == "LeftHand";
                        if (isLeft) left=t; else right=t;
                        var model=Resources.Load<GameObject>("QuestTouch/"+(isLeft?"left":"right"));
                        if (model) Instantiate(model,t,false);
                    }
        SetupHud();
        RefineMenuStyling();
        SetupTable();
        gameObject.AddComponent<RamkundWaterExits>().Initialize();
        var old = GameObject.Find("SandboxRitualAnchor");
        if (old) old.SetActive(false);
        foreach (var anchor in FindObjectsByType<Snan.Interaction.RitualAnchor>())
            anchor.gameObject.SetActive(false);
    }

    static void Place(RectTransform r, Vector2 corner, Vector2 offset, Vector2 size)
    {
        r.anchorMin=r.anchorMax=r.pivot=corner;
        r.anchoredPosition=offset; r.sizeDelta=size;
    }

    TMP_Text Panel(string name,Vector2 corner,Vector2 offset,Vector2 size,float fontSize)
    {
        var rect=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(hud,false); Place(rect,corner,offset,size);
        var bg=rect.GetComponent<Image>();RamkundNavigation.Round(bg);bg.color=new Color32(57,31,37,236);bg.raycastTarget=false;
        AddBrassRule(rect);
        var text=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(rect,false);var tr=text.rectTransform;tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=new Vector2(12,5);tr.offsetMax=new Vector2(-12,-5);
        text.font=ui.Mantra.GetComponentInChildren<TMP_Text>(true).font;
        text.fontSize=fontSize;text.color=new Color32(255,239,210,255);text.alignment=TextAlignmentOptions.MidlineLeft;text.raycastTarget=false;
        return text;
    }

    static void AddBrassRule(RectTransform panel)
    {
        var rule = new GameObject("Brass rule",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        rule.transform.SetParent(panel,false);
        var rect=rule.rectTransform;
        rect.anchorMin=rect.anchorMax=new Vector2(0,.5f);
        rect.sizeDelta=new Vector2(2,panel.sizeDelta.y-20);
        rect.anchoredPosition=new Vector2(5,0);
        rule.color=new Color32(211,170,108,255);
        rule.raycastTarget=false;
    }

    static PrebakedTextRenderer Shaped(TMP_Text text)
    {
        var image = new GameObject("Shaped text",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(text.transform,false);
        image.rectTransform.anchorMin=Vector2.zero;
        image.rectTransform.anchorMax=Vector2.one;
        image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;
        image.raycastTarget=false;
        var renderer=text.gameObject.AddComponent<PrebakedTextRenderer>();
        renderer.SetTargets(image,text);
        return renderer;
    }

    Button Icon(string name,string icon,Vector2 corner,Vector2 offset,UnityEngine.Events.UnityAction action)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));
        go.transform.SetParent(hud,false);Place((RectTransform)go.transform,corner,offset,new Vector2(56,56));
        var bg=go.GetComponent<Image>();RamkundNavigation.Round(bg);bg.color=new Color32(94,47,47,245);
        var mark=new GameObject("Icon",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
        mark.transform.SetParent(go.transform,false);mark.rectTransform.sizeDelta=new Vector2(32,32);
        mark.texture=Resources.Load<Texture2D>("SnanIcons/"+icon);mark.raycastTarget=false;
        var button=go.GetComponent<Button>();
        var colors=button.colors;
        colors.highlightedColor=new Color32(255,236,200,255);
        colors.selectedColor=new Color32(255,216,155,255);
        button.colors=colors;
        button.onClick.AddListener(action);return button;
    }

    void SetupHud()
    {
        foreach(string n in new[]{"MenuButton","MantraButton","StepTitleBar","StepInstructionBar","InteractionPromptPanel"})
            hud.Find(n).gameObject.SetActive(false);
        Place((RectTransform)hud.Find("DipCounterPanel"),Vector2.up,new Vector2(24,-144),new Vector2(410,74));
        var chant=Panel("Snan mantra",Vector2.up,new Vector2(24,-20),new Vector2(435,114),24);
        Shaped(chant).SetText("snan.chant",MantraPlayer.DefaultSnanDevanagari,LanguageId.English);
        var details=Panel("About the Snan mantra",new Vector2(.5f,.5f),Vector2.zero,new Vector2(710,388),24);
        var detailRoot=details.transform.parent.gameObject;
        var detailRenderer=Shaped(details);
        details.rectTransform.offsetMin=new Vector2(28,24);
        details.rectTransform.offsetMax=new Vector2(-28,-50);
        var dismiss=Icon("Close mantra details","",Vector2.one,new Vector2(-12,-12),()=>detailRoot.SetActive(false));
        dismiss.transform.SetParent(detailRoot.transform,false);
        var dismissLabel=new GameObject("Close label",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        dismissLabel.transform.SetParent(dismiss.transform,false);
        dismissLabel.text="×";dismissLabel.font=details.font;dismissLabel.fontSize=34;
        dismissLabel.alignment=TextAlignmentOptions.Center;dismissLabel.raycastTarget=false;
        detailRoot.SetActive(false);
        var chantPanel=chant.transform.parent.gameObject;
        chantPanel.GetComponent<Image>().raycastTarget=true;
        chantPanel.AddComponent<Button>().onClick.AddListener(()=>
        {
            if(Services.TryGet(out ILocalizationService language))
                detailRenderer.SetText("snan.mantra_details",language.Get("snan.mantra_details"),language.Current);
            detailRoot.SetActive(!detailRoot.activeSelf);
            if(detailRoot.activeSelf)detailRoot.transform.SetAsLastSibling();
        });
        sound=Icon("Mantra music","music",Vector2.up,new Vector2(466,-20),()=>music.ToggleMantraMusic());
        instructions=Panel("Nearby instruction",Vector2.zero,new Vector2(87,24),new Vector2(500,74),23);
        instructionRenderer=Shaped(instructions);
        Icon("Instructions","info",Vector2.zero,new Vector2(24,24),()=>instructions.transform.parent.gameObject.SetActive(!instructions.transform.parent.gameObject.activeSelf));
        var exitLabel=Panel("Return to starting ghat",Vector2.zero,new Vector2(24,108),new Vector2(260,46),20);
        exitLabel.alignment=TextAlignmentOptions.Center;
        exitLabel.text="Return to ghat";
        returnLabel=exitLabel;
        var exitPanel=exitLabel.transform.parent.gameObject;
        exitPanel.GetComponent<Image>().raycastTarget=true;
        returnToGhat=exitPanel.AddComponent<Button>();
        returnToGhat.onClick.AddListener(RamkundWaterExits.ReturnToStartingGhat);
        exitPanel.SetActive(false);
        history=Panel("Ghat history",Vector2.one,new Vector2(-24,-90),new Vector2(550,330),21);
        historyRenderer=Shaped(history);
        history.transform.parent.gameObject.SetActive(false);
        Icon("Ghat history","book",Vector2.one,new Vector2(-90,-20),ShowHistory);
        Icon("Pause","pause",Vector2.one,new Vector2(-24,-20),()=>{if(Services.TryGet(out ExperienceStateMachine sm))sm.Pause();});
        var navigation=gameObject.AddComponent<RamkundNavigation>();
        navigation.Initialize(hud,instructions.font);
        Icon("Settings","gear",Vector2.right,new Vector2(-192,24),()=>{if(Services.TryGet(out ExperienceStateMachine sm))sm.Pause();ui.OpenSettings();});
        var teleport=Icon("Teleport (F3)","respawn",Vector2.right,new Vector2(-258,24),navigation.BeginRelocation);
        var teleportLabel=new GameObject("Teleport label",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        teleportLabel.transform.SetParent(teleport.transform,false);
        Place(teleportLabel.rectTransform,Vector2.up,new Vector2(-7,22),new Vector2(68,20));
        teleportLabel.font=instructions.font;teleportLabel.fontSize=15;teleportLabel.text="Teleport";
        teleportLabel.alignment=TextAlignmentOptions.Center;teleportLabel.color=new Color32(255,226,177,255);teleportLabel.raycastTarget=false;
        tooltip=Panel("Control hint",new Vector2(.5f,.5f),Vector2.zero,new Vector2(230,40),18);
        tooltip.alignment=TextAlignmentOptions.Center;
        tooltip.transform.parent.gameObject.SetActive(false);
        foreach(var button in hud.GetComponentsInChildren<Button>(true)) BindTooltip(button);
    }

    void BindTooltip(Button button)
    {
        var trigger=button.GetComponent<EventTrigger>()??button.gameObject.AddComponent<EventTrigger>();
        var label=button.GetComponentInChildren<TMP_Text>(true);
        string fallback=button.name;
        AddHintEvent(trigger,EventTriggerType.PointerEnter,()=>
        {
            string caption=fallback=="Marker"?"Temple marker":fallback;
            if(label&&label.text.Length>1&&label.text.Length<32)caption=label.text;
            tooltip.text=caption;
            var popup=(RectTransform)tooltip.transform.parent;
            var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(hud,button.transform);
            var hudRect=((RectTransform)hud).rect;
            Vector3 p=bounds.center+Vector3.up*(bounds.extents.y+popup.rect.height/2+9);
            if(p.y+popup.rect.height/2>hudRect.yMax)p.y=bounds.min.y-popup.rect.height/2-9;
            p.x=Mathf.Clamp(p.x,hudRect.xMin+popup.rect.width/2+4,hudRect.xMax-popup.rect.width/2-4);
            popup.localPosition=p;
            popup.SetAsLastSibling();popup.gameObject.SetActive(true);
        });
        AddHintEvent(trigger,EventTriggerType.PointerExit,()=>tooltip.transform.parent.gameObject.SetActive(false));
        AddHintEvent(trigger,EventTriggerType.PointerClick,()=>tooltip.transform.parent.gameObject.SetActive(false));
    }

    static void AddHintEvent(EventTrigger target,EventTriggerType type,UnityEngine.Events.UnityAction action)
    {
        var entry=new EventTrigger.Entry{eventID=type};
        entry.callback.AddListener(_=>action());
        target.triggers.Add(entry);
    }

    void RefineMenuStyling()
    {
        var language=ui.GetComponentInChildren<LanguageSelectScreen>(true);
        foreach(var button in ui.GetComponentsInChildren<Button>(true))
        {
            if(button.targetGraphic is Image background &&
                (background.sprite==null||background.sprite.name=="Panel_Parchment"))
                RamkundNavigation.Round(background);
            if(!language||!button.transform.IsChildOf(language.transform)||
                (button.name!="BtnHindi"&&button.name!="BtnMarathi"))continue;
            var label=button.GetComponentInChildren<TMP_Text>(true);
            if(label)label.rectTransform.localScale*=.80f;
        }
    }

    void ShowHistory()
    {
        if(Services.TryGet(out ILocalizationService loc))
        {
            string content=string.Join("\n\n",new[]{loc.Get("outro.card1.body"),loc.Get("outro.card2.body"),loc.Get("outro.card3.body")});
            historyRenderer.SetText("snan.history",content,loc.Current);
        }
        history.transform.parent.gameObject.SetActive(!history.transform.parent.gameObject.activeSelf);
    }

    void SetupTable()
    {
        var spawn=FindAnyObjectByType<PlayerSpawnPoint>().transform;
        var pos=spawn.position+spawn.right*2.4f;
        if(Physics.Raycast(pos+Vector3.up*3,Vector3.down,out var hit,8,LayerMask.GetMask("Ground"),QueryTriggerInteraction.Ignore))pos=hit.point;
        table=new GameObject("Diya offering table").transform;table.SetParent(transform,false);table.position=pos;table.rotation=Quaternion.Euler(0,spawn.eulerAngles.y,0);
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.color=new Color32(104,67,44,255);
        Part("Tabletop",new Vector3(0,.83f,0),new Vector3(1.55f,.1f,.7f),mat);
        foreach(float x in new[]{-.63f,.63f})foreach(float z in new[]{-.25f,.25f})Part("Leg",new Vector3(x,.4f,z),new Vector3(.085f,.8f,.085f),mat);
        for(int i=0;i<lamps.Length;i++)Restock(i);
    }

    void Part(string name,Vector3 pos,Vector3 size,Material m)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(table,false);o.transform.localPosition=pos;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;
    }
    void Restock(int index)
    {
        lamps[index]=Instantiate(diyaPrefab,table);
        ResetLamp(index);
    }
    void ResetLamp(int index)
    {
        var lamp=lamps[index];lamp.transform.SetParent(table,false);lamp.transform.localPosition=new Vector3((index-1)*.45f,.89f,0);lamp.transform.localRotation=Quaternion.identity;lamp.gameObject.SetActive(true);
    }

    static bool Grip(XRNode node)
    {
        var device=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
        return device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton,out bool down)&&down;
    }

    void TakeLamp(int index, Transform hand, bool vr)
    {
        held=lamps[index]; slot=index; holder=hand;
        held.transform.SetParent(hand,false);
        held.transform.localPosition=vr?Vector3.forward*.05f:new Vector3(.2f,-.25f,.45f);
    }

    bool CanFloatAt(Vector3 position, bool vr, out WaterZone zone)
    {
        if (!WaterZone.TryFindColumnAt(position,out zone)) return false;
        float surface=zone.GetHeight(position);
        if (Mathf.Abs(position.y-surface)>(vr?.85f:2.1f)) return false;
        return !Physics.Raycast(position+Vector3.up*.05f,Vector3.down,
            Mathf.Max(0f,position.y-surface+.025f),LayerMask.GetMask("Ground"),QueryTriggerInteraction.Ignore);
    }

    void ReleaseLamp(bool vr)
    {
        Vector3 position=held.transform.position;
        if (CanFloatAt(position,vr,out WaterZone water))
        {
            held.transform.SetParent(null,true);
            held.Launch(position,water);
            held.SetReleaseCallback(lamp=>Destroy(lamp.gameObject));
            Restock(slot);
            offeringFeedbackUntil=Time.unscaledTime+3.5f;
        }
        else ResetLamp(slot);
        held=null;
    }

    void LateUpdate()
    {
        if(!director||!director.IsRunning)
        {
            if(started)
            {
                music.StopMantraMusic();
                if(held){ ResetLamp(slot); held=null; }
                history.transform.parent.gameObject.SetActive(false);
            }
            started=false;
            return;
        }
        if(!started){started=true;if(!music.IsMusicPlaying)music.ToggleMantraMusic();}
        if(!hud.gameObject.activeInHierarchy||!Camera.main)return;
        var cam=Camera.main.transform;bool vr=left&&left.gameObject.activeInHierarchy;
        bool lg=vr&&Grip(XRNode.LeftHand),rg=vr&&Grip(XRNode.RightHand);
        bool key=!vr&&Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame;
        var wading=cam.GetComponentInParent<WadingController>();
        bool wet=wading!=null&&wading.IsWading;
        bool needExit=wet&&wading.CurrentDepth>1.3f;
        returnToGhat.gameObject.SetActive(needExit);
        if(needExit) returnLabel.text=vr?"Return to ghat":"G  ·  Return to ghat";
        if(needExit&&!vr&&Keyboard.current!=null&&Keyboard.current.gKey.wasPressedThisFrame)
        {
            RamkundWaterExits.ReturnToStartingGhat();
            return;
        }
        string hint=wet?(wading.CanDip?(vr?"dipVr":"dipFlat"):"deeper"):"water";
        if(!held)
        {
            if (Time.unscaledTime<offeringFeedbackUntil) hint="offered";
            else if (!wet && Vector3.Distance(cam.position,table.position)<3.4f) hint="table";
            for(int i=0;i<lamps.Length;i++)
            {
                Vector3 position=lamps[i].transform.position;
                bool nearLeft=vr&&Vector3.Distance(left.position,position)<=.28f;
                bool nearRight=vr&&Vector3.Distance(right.position,position)<=.28f;
                bool nearFlat=!vr&&Vector3.Distance(cam.position,position)<=1.9f;
                if(!nearLeft&&!nearRight&&!nearFlat) continue;
                hint=vr?"grabVr":"grabFlat";
                Transform pickingHand=nearLeft&&lg&&!leftGrip?left:nearRight&&rg&&!rightGrip?right:nearFlat&&key?cam:null;
                if(pickingHand!=null)
                {
                    TakeLamp(i,pickingHand,vr);
                    break;
                }
            }
        }
        else
        {
            bool over=CanFloatAt(held.transform.position,vr,out _);
            hint=over?(vr?"dropVr":"dropFlat"):"carry";
            if(key||(vr&&!(holder==left?lg:rg))) ReleaseLamp(vr);
        }
        leftGrip=lg;rightGrip=rg;
        if(Services.TryGet(out ILocalizationService loc))
        {
            string message=loc.Get("snan."+hint);
            if(message!=lastHint){instructionRenderer.SetText("snan."+hint,message,loc.Current);lastHint=message;}
        }
        sound.targetGraphic.color=music.IsMusicPlaying?new Color32(125,63,45,255):new Color32(61,53,53,255);
    }
}
