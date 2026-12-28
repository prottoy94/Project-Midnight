#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Midnight
{
    // Pictures and picture times of the two great crossings, part of the Places check.
    public sealed partial class QuayRace
    {
        // Moves the clock of the lights to a moment of the round.
        void Turn(char node,float second)=>shift+=Mathf.Repeat(second-CrossingLayout.Second(node,Beat),CrossingLayout.Cycle);

        IEnumerator Crossings(bool rainy)
        {
            Garage();Choose(4);
            crowded=1;
            const float walk=2*CrossingLayout.Turn;
            foreach(char node in CrossingLayout.Nodes)
            {
                var c=CityRoads.Node(node);
                var exits=CrossingLayout.Exits(node);
                var corners=CrossingLayout.Corners(node);
                CrossingLayout.Corner island=null,shops=null;
                foreach(var x in corners) { if(x.Island) island=x; else if(shops==null) shops=x; }
                var over=System.Linq.Enumerable.First(CrossingLayout.Links(node),l=>l.Over);
                Vector3 e0=exits[0].Way,e1=exits[1].Way,s0=exits[0].Side;
                IEnumerator Look(string name,Vector3 car,Vector3 facing,Vector3 eye,Vector3 at,float second,bool meter=false)
                {
                    Place(player,car,facing);
                    yaw=Quaternion.LookRotation(facing).eulerAngles.y;
                    streets.Weather.Cut();
                    study=eye!=Vector3.zero;
                    studyEye=eye;studyTarget=at;
                    Turn(node,second-1.2f);
                    yield return new WaitForSeconds(1.2f);
                    // Measured without the frame cap.
                    int sync=QualitySettings.vSyncCount,cap=Application.targetFrameRate;
                    if(meter) { QualitySettings.vSyncCount=0;Application.targetFrameRate=-1; }
                    yield return meter?Meter("Cross"+node+name):Snap("Cross"+node+name);
                    if(meter) { QualitySettings.vSyncCount=sync;Application.targetFrameRate=cap; }
                    if(meter) Debug.Log($"MIDNIGHT PLACES cross={node}{name} people={people.Drawn}");
                }
                var line=c+e0*(CrossingLayout.Stop+4)-Vector3.Cross(Vector3.up,-e0)*3.2f;
                string wet=rainy?"Rain":"";
                yield return Look(wet+"Wait",line,-e0,Vector3.zero,default,walk+14,true);
                yield return Look(wet+"Eye",line,-e0,island.At(.03f)+island.Way*2.6f+Vector3.up*2.3f,c+Vector3.up*7,walk+12,true);
                if(rainy) continue;
                yield return Look("Above",line,-e0,c+shops.Way*30+Vector3.up*(node=='E'?70:62)-e1*70,c,walk+16,true);
                yield return Look("Middle",line,-e0,c-over.Way*20+Vector3.up*1.7f,c+over.Way*20+Vector3.up*3.6f,walk+17);
                yield return Look("Close",line,-e0,over.Start+over.Way*9+over.Side*3.4f+Vector3.up*1.6f,over.Start-over.Way*4+Vector3.up*1.2f,walk+3.4f);
                yield return Look("Fox",line,-e0,c+island.Way*51.5f+island.Side*4+Vector3.up*1.7f,c+island.Way*59+island.Side*2+Vector3.up*1.9f,walk-9);
                yield return Look("Drive",c+e0*28-Vector3.Cross(Vector3.up,-e0)*3.2f,-e0,Vector3.zero,default,walk+13);
                yield return Look("Green",c+e1*112-Vector3.Cross(Vector3.up,-e1)*3.2f,-e1,Vector3.zero,default,CrossingLayout.Turn+5);
                yield return Look("Queue",line,-e0,c+e1*(CrossingLayout.Stop-9)+Vector3.up*3+exits[1].Side*3,c+e1*110+Vector3.up*2,walk-3);
                for(int k=0;k<corners.Count;k++)
                {
                    var corner=corners[k];
                    yield return Look("Corner"+k,line,-e0,c-corner.Way*34+Vector3.up*3.4f,c+corner.Way*66+Vector3.up*(corner.Island?4:17),walk+12);
                }
                // The same people on the lower preset.
                Preferences.high=false;Preferences.Apply(streets,lens);
                yield return Look("Low",line,-e0,island.At(.03f)+island.Way*2.6f+Vector3.up*2.3f,c+Vector3.up*7,walk+12,true);
                Preferences.high=true;Preferences.Apply(streets,lens);
                study=false;
            }
            study=false;
        }

        // A drive right through the crowd, in time with the real loop: nobody may stand where the car is.
        IEnumerator ThroughTheCrowd()
        {
            Garage();Choose(4);
            crowded=1;
            foreach(char node in CrossingLayout.Nodes)
            {
                var c=CityRoads.Node(node);
                var exit=CrossingLayout.Exits(node)[1];
                var f=-exit.Way;
                var crowd2=people.Walk(node);
                float least=99,fastest=0;
                int met=0;
                Place(player,c-f*84-Vector3.Cross(Vector3.up,f)*3.2f,f);
                yaw=Quaternion.LookRotation(f).eulerAngles.y;
                streets.Weather.Cut();
                Turn(node,2*CrossingLayout.Turn+9);
                float limit=Time.time+16;
                bool shot=false;
                while(Time.time<limit && Vector3.Dot(player.Centre-c,f)<62)
                {
                    float off=Vector3.Dot(player.Centre-c,Vector3.Cross(Vector3.up,f))+3.2f;
                    input=new DriverCommand(Mathf.Clamp(-off*.12f-Vector3.SignedAngle(f,player.transform.forward,Vector3.up)*.05f,-1,1),player.ForwardSpeed<17?1:0,0);
                    yield return new WaitForEndOfFrame();
                    fastest=Mathf.Max(fastest,player.Speed);
                    foreach(var p in crowd2.People)
                    {
                        if(!p.OnRoad) continue;
                        var d=player.transform.InverseTransformPoint(p.At);
                        float gap=Mathf.Max(Mathf.Abs(d.x)-1,Mathf.Abs(d.z)-2.35f);
                        least=Mathf.Min(least,gap);
                        if(gap<3) met++;
                    }
                    if(!shot && Vector3.Dot(player.Centre-c,f)>-12) { shot=true;yield return Snap("Cross"+node+"Through"); }
                }
                input=default;
                Debug.Log($"MIDNIGHT PLACES through={node} speed={fastest*3.6f:F0} met={met} gap={least:F2}");
                if(!Expect(least>.2f && met>5,$"somebody was touched at {node}: {least:F2} met={met}")) yield break;
            }
        }
    }
}
#endif
