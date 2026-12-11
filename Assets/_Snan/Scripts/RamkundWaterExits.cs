using System.Collections.Generic;
using System.Linq;
using Snan.Core;
using Snan.Ritual;
using Snan.Water;
using UnityEngine;

public sealed class RamkundWaterExits : MonoBehaviour
{
    public void Initialize()
    {
        var colliders=FindObjectsByType<MeshCollider>();
        var endpoints=colliders.Where(c=>c.name.StartsWith("Ghat_")&&c.name.Contains("_Steps_C")&&c.name.EndsWith("_Step01")).ToArray();
        var stairs=colliders.Where(c=>c.name.StartsWith("Ghat_")&&c.name.Contains("_Steps_C"))
            .ToLookup(c=>c.name.Substring(0,c.name.LastIndexOf("_Step",System.StringComparison.Ordinal)));
        var bed=colliders.Where(c=>c.name=="Terrain_Base"||c.name.StartsWith("Riverbed_")).ToArray();
        var root=new GameObject("Submerged ghat approaches");
        root.transform.SetParent(transform,false);
        foreach(var lowest in endpoints)
        {
            var section=stairs[lowest.name.Substring(0,lowest.name.Length-7)];
            var highest=section.OrderByDescending(c=>c.bounds.max.y).First();
            Vector3 outward=lowest.bounds.center-highest.bounds.center;
            outward.y=0;
            if(outward.sqrMagnitude<.09f)continue;
            outward.Normalize();
            Vector3 side=Vector3.Cross(Vector3.up,outward);
            Vector3 center=lowest.bounds.center;
            float best=-100;
            Vector3 toe=default;
            float bedY=0,length=0;
            foreach(float lateral in new[]{0f,-.8f,.8f,-1.5f,1.5f,-2.5f,2.5f})
            foreach(float longitudinal in new[]{0f,.1f,.24f,.38f})
            {
                Vector3 point=center+side*lateral+outward*longitudinal;
                if(!lowest.Raycast(new Ray(point+Vector3.up*6,Vector3.down),out RaycastHit step,12)||step.normal.y<.8f)continue;
                foreach(float reach in new[]{2f,3f,4f,5.8f,7.2f})
                {
                    Vector3 end=step.point+outward*reach;
                    if(!WaterZone.TryFindColumnAt(end,out var water)||step.point.y>water.GetHeight(end)+.38f)continue;
                    if(!WaterZone.TryFindColumnAt(Vector3.Lerp(step.point,end,.45f),out var mid)||mid!=water)continue;
                    if(!SampleBed(bed,end,out float ground)||ground>step.point.y-.54f)continue;
                    float drop=step.point.y-ground;
                    if(drop/reach>.57f)continue;
                    bool supported=true;
                    foreach(float edge in new[]{-.78f,.78f})
                    {
                        if(!lowest.Raycast(new Ray(step.point+side*edge+Vector3.up*2,Vector3.down),out RaycastHit edgeHit,3)||
                           Mathf.Abs(edgeHit.point.y-step.point.y)>.08f||
                           !water.ContainsXZ(end+side*edge)||
                           !SampleBed(bed,end+side*edge,out float edgeHeight)||
                           Mathf.Abs(edgeHeight-ground)>.34f)
                        {supported=false;break;}
                    }
                    if(!supported)continue;
                    float score=drop-.22f*reach-.08f*Mathf.Abs(lateral);
                    if(score<=best)continue;
                    toe=step.point;bedY=ground;length=reach;best=score;
                }
            }
            if(length>0)MakeRamp(root.transform,lowest,toe,outward,side,length,bedY);
        }
    }

    static bool SampleBed(IEnumerable<MeshCollider> bed,Vector3 point,out float height)
    {
        height=float.NegativeInfinity;
        var ray=new Ray(new Vector3(point.x,point.y+12,point.z),Vector3.down);
        foreach(var c in bed)if(c.Raycast(ray,out RaycastHit h,55))height=Mathf.Max(height,h.point.y);
        return !float.IsNegativeInfinity(height);
    }

    static void MakeRamp(Transform parent,MeshCollider stairs,Vector3 toe,Vector3 direction,Vector3 side,float length,float bedY)
    {
        var start=toe-direction*.08f-Vector3.up*.018f;
        var end=toe+direction*length;
        end.y=bedY+.045f;
        var vertices=new[]{start-side*.8f,start+side*.8f,end-side*.8f,end+side*.8f,
            start-side*.8f-Vector3.up*.32f,start+side*.8f-Vector3.up*.32f,end-side*.8f-Vector3.up*.32f,end+side*.8f-Vector3.up*.32f};
        var mesh=new Mesh{name=stairs.name+" submerged approach"};
        mesh.vertices=vertices;
        mesh.triangles=new[]{0,2,1,1,2,3,4,5,6,5,7,6,0,1,4,1,5,4,2,6,3,3,6,7,0,4,2,2,4,6,1,3,5,3,7,5};
        mesh.uv=vertices.Select(v=>new Vector2(v.x*.5f,v.z*.5f)).ToArray();
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
        go.transform.SetParent(parent,true);
        go.layer=LayerMask.NameToLayer("Ground");
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshCollider>().sharedMesh=mesh;
        var renderer=stairs.GetComponent<Renderer>();
        if(renderer)go.GetComponent<MeshRenderer>().sharedMaterial=renderer.sharedMaterial;
    }

    public static void ReturnToStartingGhat()
    {
        var spawn=FindAnyObjectByType<PlayerSpawnPoint>();
        if(spawn)spawn.TeleportPlayerToSpawn();
    }
}
