using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // South Docks, the Skyway, East Harbour and the Airport beyond their first rows
        // of buildings. All of it is decoration without colliders. It stands behind the
        // rails, on the water or above the road.
        MarketBuilder yard;
        Transform shoreline,fittings;
        readonly List<Vector3> palms=new List<Vector3>();
        readonly List<(Vector3 at,Vector3 face,char node)> shelters=new List<(Vector3,Vector3,char)>();

        IEnumerable<int> Shores(bool titleOnly)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var clock=System.Diagnostics.Stopwatch.StartNew();
            int before=vertexTotal;
            var spent=new System.Text.StringBuilder("SHORE STEPS");
            void Mark(string name) { spent.Append($" {name}={vertexTotal-before}v/{clock.ElapsedMilliseconds}ms");clock.Restart();before=vertexTotal; }
#endif
            shoreline=new GameObject("Harbour and Airport").transform;
            shoreline.SetParent(streets,false);
            fittings=new GameObject("Harbour / small fittings").transform;
            fittings.SetParent(shoreline,false);
            fine.Add(fittings.gameObject);
            yard=new MarketBuilder(Lamps);
            foreach(var _ in ContainerPort()) yield return 0;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("docks");
#endif
            foreach(var _ in SkywayTowers()) yield return 0;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("skyway");
#endif
            if(!titleOnly)
            {
                foreach(var _ in EastShore()) yield return 0;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                Mark("east");
#endif
                foreach(var _ in AirportIsland()) yield return 0;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                Mark("airport");
#endif
            }
            for(int i=0;i<palms.Count;i++)
            {
                yard.Palm(palms[i],1,i);
                if(i%14==13) Settle();
            }
            Settle();
            for(int i=0;i<shelters.Count;i++)
            {
                yard.Shelter(shelters[i].at,shelters[i].face,shelters[i].node,i);
                if(i%6==5) Settle();
            }
            Settle();
            yield return 0;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("rims");
            Debug.Log(spent.ToString());
#endif
        }

        // Ends one batch, so that the camera can skip what it does not see.
        void Settle()
        {
            var finish=Kit.Tint("FFFFFF",24);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Guard(yard.shell);Guard(yard.trim);
            foreach(var painted in groups.Values) Guard(painted);
#endif
            yard.shell.Build(shoreline,finish,world,false,LargeLayer);
            yard.trim.Build(fittings,finish,world,false,SmallLayer);
            yard.Renew();
            Flush(shoreline,world);
        }

        // A paved platform with a concrete edge that goes down below the water.
        // Corners run clockwise as seen from above.
        void Quay(string paving,float y,params Vector2[] corners)
        {
            var top=Paint(paving,18);
            var wall=Paint("28334B",16);
            Vector3 P(int i) { var c=corners[i%corners.Length];return new Vector3(c.x,y,c.y); }
            for(int i=1;i+1<corners.Length;i+=2)
                top.Quad(P(0),P(i),P(i+1),i+2<corners.Length?P(i+2):P(i+1),true);
            for(int i=0;i<corners.Length;i++) wall.Quad(P(i),P(i+1),P(i+1)-Up*11,P(i)-Up*11,true);
        }

        sealed partial class MarketBuilder
        {
            const int Steelwork=0x59646B;

            // Everything after this call is measured from one point. Z runs along face.
            public void Stand(Vector3 at,Vector3 face,int k)
            {
                lot=new MarketLot(at,face,0,0,0,k,"",0);
                seed=k;
                dice=new Dice(k*31+7);
            }

            // A square beam between two points.
            void Girder(Vector3 a,Vector3 b,float wide,int rgb,int finish=Alloy,float tall=0)
            {
                var f=(b-a).normalized;
                var r=Vector3.Cross(Mathf.Abs(f.y)>.95f?lot.Face:Up,f).normalized*(wide*.5f);
                var u=Vector3.Cross(f,r).normalized*((tall>0?tall:wide)*.5f);
                shell.Quad(a-r+u,b-r+u,b+r+u,a+r+u);
                shell.Quad(a+r-u,b+r-u,b-r-u,a-r-u);
                shell.Quad(a+r+u,b+r+u,b+r-u,a+r-u);
                shell.Quad(a-r-u,b-r-u,b-r+u,a-r+u);
                shell.Coat(rgb,finish);
            }
            void Bar(float x0,float y0,float z0,float x1,float y1,float z1,float wide,int rgb,float tall=0)=>
                Girder(At(x0,y0,z0),At(x1,y1,z1),wide,rgb,Alloy,tall);

            // One panel with upright folds, such as a steel box or a shed wall.
            void Folds(Vector3 c,Vector3 n,float w,float h,int rgb,float pitch=.36f)
            {
                var side=Vector3.Cross(n,Up)*(.5f*w);var up=Up*(.5f*h);
                shell.Quad(c-side-up,c-side+up,c+side+up,c+side-up);
                shell.Grid(rgb,RoofTile,0,w/pitch*.2f,0,1,1);
            }

            // A fence of upright bars between two points on the ground.
            void Fence(float x0,float z0,float x1,float z1,float low,float high,int rgb)
            {
                Vector3 a=At(x0,low,z0),b=At(x1,low,z1);
                shell.Quad(a,a+Up*high,b+Up*high,b);
                shell.Grid(rgb,Rail,0,Mathf.Max(1,Mathf.Round(Vector3.Distance(a,b)/4.4f)),0,1,1);
                shell.Quad(b,b+Up*high,a+Up*high,a);
                shell.Grid(rgb,Rail,0,Mathf.Max(1,Mathf.Round(Vector3.Distance(a,b)/4.4f)),0,1,1);
            }

            // A tall mast with a ring of floodlights.
            public void FloodMast(Vector3 foot,float high,string hex,float power,float range)
            {
                Stand(foot,Vector3.back,0);
                ColorUtility.TryParseHtmlString("#"+hex,out var c);
                int rgb=(int)(c.r*255)<<16|(int)(c.g*255)<<8|(int)(c.b*255);
                shell.Limb(foot,foot+Up*high,.40f,.16f,6,0x6E777C,Alloy,0);
                Box(0x8C857A,Cement,0,.45f,0,1.7f,.9f,1.7f);
                for(int i=0;i<6;i++)
                {
                    var way=Quaternion.Euler(0,i*60+15,0)*Vector3.forward;
                    var at=foot+Up*(high-.2f)+way*1.25f;
                    shell.Box(at,way,new Vector3(1.0f,.36f,.62f));
                    shell.Coat(0x23282C,Alloy);
                    shell.Box(at+way*.10f-Up*.20f,way,new Vector3(.84f,.06f,.50f));
                    shell.Coat(rgb,Light);
                    Rod(shell,foot+Up*(high-.2f),at,.10f,Steelwork);
                }
                lamps.Street(foot+Up*(high-.5f),foot.y,hex,power,range);
            }

            // A slim street lamp with one arm, for quays, aprons and the promenade.
            public void QuayLamp(Vector3 foot,Vector3 arm,float high,string hex,float power,float range)
            {
                Stand(foot,arm,0);
                ColorUtility.TryParseHtmlString("#"+hex,out var c);
                int rgb=(int)(c.r*255)<<16|(int)(c.g*255)<<8|(int)(c.b*255);
                shell.Limb(foot,foot+Up*high,.12f,.07f,5,0x4A555C,Alloy,0);
                Box(0x4A555C,Alloy,0,high,.55f,.12f,.10f,1.3f);
                Box(0x23282C,Alloy,0,high-.02f,1.15f,.34f,.14f,.9f);
                Box(rgb,Light,0,high-.11f,1.15f,.26f,.05f,.76f);
                lamps.Street(foot+arm*1.15f+Up*(high-.2f),foot.y,hex,power,range);
            }

            // A palm: a ringed trunk with a slight lean and long fronds that hang down.
            public void Palm(Vector3 root,float size,int k)
            {
                var pick=new Dice(k*613+29);
                float high=size*pick.Between(6.6f,9.4f),spin=pick.Next()*6.28f;
                var lean=Flat(spin)*(high*pick.Between(.02f,.10f));
                Vector3 knee=root+Up*(high*.5f)+lean*.3f,top=root+Up*high+lean;
                shell.Limb(root-Up*.2f,knee,.21f*size,.15f*size,6,0x8A7E6C,Bark,0);
                shell.Limb(knee,top,.15f*size,.12f*size,6,0x8A7E6C,Bark,high*.5f);
                int count=13;
                for(int i=0;i<count;i++)
                {
                    float g=spin+i*2.39996f,rise=Mathf.Lerp(.95f,-.35f,i/(count-1f)),reach=size*pick.Between(2.5f,3.2f);
                    var way=Flat(g);
                    var across=Flat(g+1.5708f);
                    Vector3 last=top;
                    // Each frond bends down in three pieces.
                    for(int j=0;j<3;j++)
                    {
                        float slope=rise-j*.62f;
                        var dir=(way+Up*slope).normalized;
                        var next=last+dir*(reach/3);
                        float wide=size*(j==0?.52f:j==1?.62f:.42f);
                        int green=j==2?0x6F8A46:i%3==0?0x57773C:0x4C6B36;
                        shell.Spray((last+next)*.5f,across*wide,dir*(reach/6*1.25f),top-Up*.6f,Up*.9f,green,Sprig,LeafSheet.Bamboo);
                        last=next;
                    }
                }
                shell.Limb(top-Up*.35f,top+Up*.25f,.20f*size,.05f,5,0x6B7A42,Bark,0);
            }

            // A bus shelter: a glass wall, a bench, a lit timetable and one lamp.
            public void Shelter(Vector3 at,Vector3 face,char node,int k)
            {
                Stand(at,face,k);
                const float w=7;
                bool air="LVWXY".IndexOf(node)>=0;
                int paint=air?0x2E6B66:0x35566A;
                for(int s=-1;s<=1;s+=2)
                    for(int t=0;t<2;t++) Box(paint,Alloy,s*(w*.5f-.2f),1.3f,-.9f+t*1.5f,.12f,2.6f,.12f);
                Pane(0,1.35f,-.92f,w-.5f,1.8f,0x9FC7C4,Tinted);
                Panel(shell,At(0,1.35f,-.96f),-lot.Face,w-.5f,1.8f,0x9FC7C4,Tinted);
                Box(paint,Alloy,0,2.68f,.1f,w+.3f,.14f,2.5f);
                Box(0xF1F6FF,Light,0,2.57f,.2f,w*.8f,.05f,.16f);
                Box(0x8A5A36,Timber,-.6f,.48f,-.45f,w*.55f,.08f,.44f);
                for(int s=-1;s<=1;s+=2) Box(Iron,Alloy,-.6f+s*1.5f,.24f,-.45f,.08f,.44f,.36f);
                Pane(w*.5f-1.1f,1.4f,-.84f,1.1f,1.7f,0xFFF0D0,Menu,k%19);
                Board(At(0,3.0f,1.2f),lot.Face,3.4f,.46f,.12f,air?CitySigns.Port[8]:CitySigns.Port[9],Enamel41,air?0x0C8FA0:0x1E5FC4,false,true);
                // A litter bin and a post with the name of the stop.
                Box(0x3E6B57,Alloy,-w*.5f-.8f,.45f,.2f,.5f,.9f,.5f);
                Box(0x4A555C,Alloy,w*.5f+.9f,1.4f,1,.10f,2.8f,.10f);
                Board(At(w*.5f+.9f,2.7f,1),lot.Across,.7f,.7f,.10f,"P",Lightbox40,0x155FB5,false,true);
                lamps.Glow(At(0,2.4f,.5f),0xEAF2FF,13,16);
            }
        }
    }
}
