using Snan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class RamkundNavigation : MonoBehaviour
{
    const float MapHalfExtent = 172f;
    static readonly Color Ink = new Color32(48,32,34,255);
    static readonly Color Brass = new Color32(246,209,147,255);
    static Sprite rounded;
    Texture2D mapTexture;
    TMP_FontAsset font;
    RectTransform overlay, map, miniMarker, mapMarker;
    TMP_Text description, flightHint;
    Camera flyCamera, previousCamera;
    LineRenderer landingRing;
    GameObject player;
    bool targetingMap;
    bool hadLockedCursor;

    public static void Round(Image image)
    {
        if (!rounded)
        {
            const int size=40, radius=9;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float dx=Mathf.Max(0,radius-Mathf.Min(x+.5f,size-x-.5f));
                float dy=Mathf.Max(0,radius-Mathf.Min(y+.5f,size-y-.5f));
                pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(radius+.5f-Mathf.Sqrt(dx*dx+dy*dy)));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            rounded=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(10,10,10,10));
        }
        image.sprite=rounded;
        image.type=Image.Type.Sliced;
    }

    public void Initialize(Transform hud,TMP_FontAsset face)
    {
        font=face;
        mapTexture=Resources.Load<Texture2D>("SnanIcons/ghat_map");
        var mini=Box(hud,"Open ghat map (F2)",Vector2.right,new Vector2(-24,24),new Vector2(156,156));
        mini.GetComponent<Image>().color=Brass;
        var miniMap=Artwork(mini,new Vector2(146,146));
        Label(mini,"N",new Vector2(-56,54),new Vector2(23,24),17);
        var mapIcon=new GameObject("Expand map",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
        mapIcon.transform.SetParent(mini,false);
        mapIcon.rectTransform.anchoredPosition=new Vector2(52,-53);
        mapIcon.rectTransform.sizeDelta=new Vector2(36,36);
        mapIcon.raycastTarget=false;
        mapIcon.texture=Resources.Load<Texture2D>("SnanIcons/map");
        miniMarker=Dot(miniMap,new Color32(255,244,207,255),10);
        mini.gameObject.AddComponent<Button>().onClick.AddListener(()=>OpenMap(false));

        overlay=Box(hud,"Ghat map",new Vector2(.5f,.5f),Vector2.zero,new Vector2(760,740));
        overlay.GetComponent<Image>().color=Ink;
        Label(overlay,"Ghat map  •  Panchavati",new Vector2(0,329),new Vector2(620,46),32);
        map=Artwork(overlay,new Vector2(570,570));
        map.anchoredPosition=new Vector2(0,10);
        var mapClick=new EventTrigger.Entry { eventID=EventTriggerType.PointerClick };
        mapClick.callback.AddListener(eventData=>ChooseFromPointer((PointerEventData)eventData));
        map.gameObject.AddComponent<EventTrigger>().triggers.Add(mapClick);
        mapMarker=Dot(map,Color.white,13);
        description=Label(overlay,"Select a temple marker to see its name.",new Vector2(0,-310),new Vector2(660,45),23);
        var close=Box(overlay,"Close map",Vector2.one,new Vector2(-17,-17),new Vector2(44,44));
        Label(close,"×",Vector2.zero,new Vector2(44,44),34);
        close.gameObject.AddComponent<Button>().onClick.AddListener(Close);

        var names=new[]{"Kapaleshwar_Mandir","SundarNarayan_Mandir","GangaGhat_Mandir","SitaKund_SilverMandir","Dutondya_Maruti_Mandir","Ekmukhi_Datta_Mandir","Triveni_BlackStone_Mandir","Triveni_GoldenDome_Mandir","Mahanubhav_Mandir","Talav_Island_Shrine","LaxmanKund_Mandap","GodaGhat_Shrine","Ramkund_Chakri","Yashwantrao_Mamledar_Mandir"};
        var labels=new[]{"Kapaleshwar Mandir","Sundar Narayan Mandir","Ganga Ghat Mandir","Sita Kund Silver Mandir","Dutondya Maruti Mandir","Ekmukhi Datta Mandir","Triveni Black Stone Mandir","Triveni Golden Dome Mandir","Mahanubhav Mandir","Talav Island Shrine","Laxman Kund Mandap","Goda Ghat Shrine","Ramkund Chakri","Yashwantrao Mamledar Mandir"};
        for(int i=0;i<names.Length;i++)
        {
            var landmark=GameObject.Find("Landmark_"+names[i]);
            if(!landmark)continue;
            var renderer=landmark.GetComponentInChildren<Renderer>();
            var pin=Dot(map,Brass,19);
            SetLocation(pin,renderer?renderer.bounds.center:landmark.transform.position);
            pin.GetComponent<Image>().raycastTarget=true;
            string title=labels[i];
            pin.gameObject.AddComponent<Button>().onClick.AddListener(()=>{if(!targetingMap)description.text=title;});
        }
        overlay.gameObject.SetActive(false);
        var flight=Box(hud,"Relocation instructions",Vector2.up,new Vector2(476,-20),new Vector2(780,96));
        flightHint=Label(flight,"",Vector2.zero,new Vector2(750,88),23);
        flight.gameObject.SetActive(false);
    }

    RectTransform Box(Transform parent,string name,Vector2 anchor,Vector2 offset,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));
        var r=(RectTransform)go.transform;
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=anchor;
        r.anchoredPosition=offset;r.sizeDelta=size;
        var image=go.GetComponent<Image>();Round(image);image.color=Ink;
        return r;
    }

    RectTransform Artwork(RectTransform parent,Vector2 size)
    {
        var img=new GameObject("Survey map",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
        img.transform.SetParent(parent,false);
        img.texture=mapTexture;
        img.rectTransform.sizeDelta=size;
        return img.rectTransform;
    }

    RectTransform Dot(RectTransform parent,Color color,float size)
    {
        var marker=Box(parent,"Marker",new Vector2(.5f,.5f),Vector2.zero,new Vector2(size,size));
        var img=marker.GetComponent<Image>();img.color=color;img.raycastTarget=false;
        return marker;
    }

    TMP_Text Label(Transform parent,string value,Vector2 pos,Vector2 size,float fontSize)
    {
        var text=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent,false);
        text.rectTransform.sizeDelta=size;text.rectTransform.anchoredPosition=pos;
        text.font=font;text.fontSize=fontSize;text.color=Brass;text.alignment=TextAlignmentOptions.Center;
        text.text=value;text.raycastTarget=false;
        return text;
    }

    static void SetLocation(RectTransform marker,Vector3 location)
    {
        var parent=(RectTransform)marker.parent;
        marker.anchoredPosition=new Vector2(Mathf.Clamp(location.x,-MapHalfExtent,MapHalfExtent)*parent.rect.width,Mathf.Clamp(location.z,-MapHalfExtent,MapHalfExtent)*parent.rect.height)/(MapHalfExtent*2);
    }

    public void OpenMap(bool chooseDestination)
    {
        if(flyCamera) return;
        if(!overlay.gameObject.activeSelf) ClaimInput();
        targetingMap=chooseDestination;
        description.text=chooseDestination?"Point at the map and select dry ground to relocate.":"Select a temple marker to see its name.";
        foreach(var button in map.GetComponentsInChildren<Button>())
            button.GetComponent<Image>().raycastTarget=!chooseDestination;
        overlay.gameObject.SetActive(true);
        overlay.SetAsLastSibling();
    }

    public void BeginRelocation()
    {
        if(!Services.TryGet(out IRigSwitcherService rig)||!rig.ActiveRig||!rig.ActiveCamera) return;
        if(rig.IsXRRigActive) {OpenMap(true);return;}
        if(overlay.gameObject.activeSelf)Close();
        ClaimInput();
        player=rig.ActiveRig;
        previousCamera=rig.ActiveCamera;
        flyCamera=new GameObject("Relocation fly camera").AddComponent<Camera>();
        flyCamera.CopyFrom(previousCamera);
        flyCamera.transform.SetPositionAndRotation(previousCamera.transform.position+Vector3.up*5,previousCamera.transform.rotation);
        previousCamera.enabled=false;
        landingRing=new GameObject("Teleport landing circle",typeof(LineRenderer)).GetComponent<LineRenderer>();
        landingRing.loop=true;landingRing.positionCount=64;landingRing.widthMultiplier=.043f;
        landingRing.material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        landingRing.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        landingRing.enabled=false;
        flightHint.transform.parent.gameObject.SetActive(true);
        flightHint.text="WASD move  ·  Q / E lower or raise  ·  Hold right mouse to look\nLeft-click a walkable surface to relocate  ·  Esc cancels";
    }

    void ClaimInput()
    {
        hadLockedCursor=Cursor.lockState==CursorLockMode.Locked;
        if(Services.TryGet(out IInputRouter input))
        {
            input.SetCursorLockRequested(false);
            input.SetGameplayInputEnabled(false);
        }
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }

    void Close()
    {
        bool owned=flyCamera||overlay.gameObject.activeSelf;
        overlay.gameObject.SetActive(false);
        if(flyCamera){Destroy(flyCamera.gameObject);flyCamera=null;}
        if(landingRing)
        {
            Destroy(landingRing.sharedMaterial);
            Destroy(landingRing.gameObject);
            landingRing=null;
        }
        if(previousCamera){previousCamera.enabled=true;previousCamera=null;}
        flightHint.transform.parent.gameObject.SetActive(false);
        bool inGameplay=Services.TryGet(out ExperienceStateMachine state)&&!state.IsPaused&&
            (state.Current==ExperienceState.Ritual||state.Current==ExperienceState.FreeRoam);
        if(owned&&inGameplay&&Services.TryGet(out IInputRouter input))
        {
            input.SetGameplayInputEnabled(true);
            input.SetCursorLockRequested(hadLockedCursor);
        }
    }

    void OnDisable()
    {
        if(overlay&&flightHint) Close();
    }

    void Update()
    {
        if(!overlay) return;
        if(Services.TryGet(out IRigSwitcherService rig)&&rig.ActiveRig)
        {
            SetLocation(miniMarker,rig.ActiveRig.transform.position);
            SetLocation(mapMarker,rig.ActiveRig.transform.position);
        }
        var keyboard=Keyboard.current;
        var mouse=Mouse.current;
        if(keyboard==null)return;
        if(!overlay.parent.gameObject.activeInHierarchy)
        {
            if(flyCamera||overlay.gameObject.activeSelf)Close();
            return;
        }
        if(keyboard.escapeKey.wasPressedThisFrame&&(flyCamera||overlay.gameObject.activeSelf)){Close();return;}
        if(keyboard.f2Key.wasPressedThisFrame){if(overlay.gameObject.activeSelf)Close();else OpenMap(false);}
        if(keyboard.f3Key.wasPressedThisFrame&&!flyCamera)BeginRelocation();
        if(!flyCamera||mouse==null)return;

        var t=flyCamera.transform;
        if(mouse.rightButton.isPressed)
        {
            Vector2 delta=mouse.delta.ReadValue()*.16f;
            float pitch=Mathf.DeltaAngle(0,t.eulerAngles.x);
            t.rotation=Quaternion.Euler(Mathf.Clamp(pitch-delta.y,-86,86),t.eulerAngles.y+delta.x,0);
        }
        Vector3 direction=t.forward*(Axis(keyboard.wKey,keyboard.sKey))+t.right*(Axis(keyboard.dKey,keyboard.aKey))+Vector3.up*Axis(keyboard.eKey,keyboard.qKey);
        Vector3 next=t.position+direction.normalized*(keyboard.leftShiftKey.isPressed?21f:9f)*Time.unscaledDeltaTime;
        t.position=new Vector3(Mathf.Clamp(next.x,-MapHalfExtent,MapHalfExtent),Mathf.Clamp(next.y,2,80),Mathf.Clamp(next.z,-MapHalfExtent,MapHalfExtent));
        bool overUi=EventSystem.current&&EventSystem.current.IsPointerOverGameObject();
        Ray ray=flyCamera.ScreenPointToRay(mouse.position.ReadValue());
        RaycastHit preview=default;
        bool surface=!overUi&&Physics.Raycast(ray,out preview,350,~0,QueryTriggerInteraction.Ignore);
        landingRing.enabled=surface;
        if(surface)
        {
            bool valid=IsLandingClear(preview,player);
            var color=valid?new Color32(255,212,127,255):new Color32(255,107,96,255);
            landingRing.sharedMaterial.SetColor("_BaseColor",color);
            landingRing.startColor=landingRing.endColor=Color.white;
            Vector3 tangent=Vector3.Cross(preview.normal,Mathf.Abs(preview.normal.y)>.9f?Vector3.forward:Vector3.up).normalized;
            Vector3 bitangent=Vector3.Cross(preview.normal,tangent);
            for(int i=0;i<landingRing.positionCount;i++)
            {
                float angle=2*Mathf.PI*i/landingRing.positionCount;
                landingRing.SetPosition(i,preview.point+preview.normal*.045f+.53f*(Mathf.Cos(angle)*tangent+Mathf.Sin(angle)*bitangent));
            }
        }
        if(mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.isPressed && !overUi)
        {
            if(!TryRelocate(ray,player))
                flightHint.text="Choose clear, dry ground with room to stand.\nWASD move  ·  Q / E altitude  ·  Right mouse look  ·  Esc cancels";
        }
    }

    static int Axis(UnityEngine.InputSystem.Controls.KeyControl plus,UnityEngine.InputSystem.Controls.KeyControl minus)
        => (plus.isPressed?1:0)-(minus.isPressed?1:0);

    void ChooseFromPointer(PointerEventData data)
    {
        if(!targetingMap)return;
        if(data.pointerCurrentRaycast.gameObject==map.gameObject&&data.pressEventCamera!=null)
        {
            Vector2 local=map.InverseTransformPoint(data.pointerCurrentRaycast.worldPosition);
            ChooseOnMap(Rect.PointToNormalized(map.rect,local));
        }
        else if(RectTransformUtility.ScreenPointToLocalPointInRectangle(map,data.position,data.pressEventCamera,out var point))
            ChooseOnMap(Rect.PointToNormalized(map.rect,point));
    }

    void ChooseOnMap(Vector2 uv)
    {
        if(!targetingMap||!Services.TryGet(out IRigSwitcherService rig))return;
        Vector3 world=new Vector3((uv.x-.5f)*MapHalfExtent*2,85,(uv.y-.5f)*MapHalfExtent*2);
        if(!TryRelocate(new Ray(world,Vector3.down),rig.ActiveRig))
            description.text="Choose a clear, dry walkway or ghat landing.";
    }

    bool TryRelocate(Ray ray,GameObject target)
    {
        if(!target||!Physics.Raycast(ray,out RaycastHit hit,350,~0,QueryTriggerInteraction.Ignore))return false;
        if(!IsLandingClear(hit,target))return false;
        PlaceOnLanding(target,hit.point+Vector3.up*.09f);
        return true;
    }

    static bool IsLandingClear(RaycastHit hit,GameObject target)
    {
        if(!target)return false;
        if(hit.collider.gameObject.layer!=LayerMask.NameToLayer("Ground"))return false;
        var controller=target.GetComponent<CharacterController>();
        float slope=controller?controller.slopeLimit:45;
        if(Vector3.Angle(hit.normal,Vector3.up)>slope||hit.point.y<-.2f)return false;
        if(Snan.Water.WaterZone.TryFindColumnAt(hit.point,out var zone)&&hit.point.y<zone.GetHeight(hit.point)+.025f)return false;
        float radius=controller?Mathf.Max(.2f,controller.radius-.025f):.28f;
        float height=controller?controller.height:1.75f;
        Vector3 destination=hit.point+Vector3.up*.09f;
        Vector3 lower=destination+Vector3.up*radius,upper=destination+Vector3.up*Mathf.Max(radius,height-radius);
        foreach(var col in Physics.OverlapCapsule(lower,upper,radius,~0,QueryTriggerInteraction.Ignore))
            if(!col.transform.IsChildOf(target.transform))return false;
        return true;
    }

    void PlaceOnLanding(GameObject target,Vector3 destination)
    {
        var controller=target.GetComponent<CharacterController>();
        if(controller)controller.enabled=false;
        if(Services.TryGet(out IRigSwitcherService rig)&&rig.IsXRRigActive&&rig.ActiveCamera)
        {
            Vector3 offset=rig.ActiveCamera.transform.position-target.transform.position;
            destination-=new Vector3(offset.x,0,offset.z);
        }
        target.transform.position=destination;
        if(controller)controller.enabled=true;
        Close();
    }

}
