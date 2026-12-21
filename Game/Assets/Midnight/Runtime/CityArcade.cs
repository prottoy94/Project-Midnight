using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // A single batch for the trim, enamel and lit panes of each road.
        // The signboard artwork is built from flat strokes facing both directions.
        void StreetBlade(Vector3 origin,Vector3 f,Vector3 outwards,int design,string lit)
        {
            Solid(Wall,origin,f,5.45f,9.2f,.52f);
            Solid(lit,origin-outwards*2.67f,f,.18f,9.2f,.57f,6);
            Solid(Steel,origin+Up*4.9f+outwards*1.5f,f,.36f,1,.26f);
            for(int side=-1;side<=1;side+=2)
            {
                var face=f*side;
                var r=Vector3.Cross(face,Up);
                var centre=origin+face*.29f;
                Vector3 At(float x,float y)=>centre+r*x+Up*y;
                void Stroke(float x1,float y1,float x2,float y2,string colour,float width=.11f)
                {
                    var a=At(x1,y1);var b=At(x2,y2);
                    var d=Vector3.Cross(face,(b-a).normalized)*width;
                    Paint(colour,6).Quad(a-d,a+d,b+d,b-d,true);
                }
                Stroke(-2.45f,4.3f,2.45f,4.3f,lit);
                Stroke(-2.45f,-4.26f,2.45f,-4.26f,lit);
                if(design==0)
                {
                    // Noodle bowl and steam.
                    Stroke(-2.1f,.9f,2.1f,.9f,Honey,.16f);
                    Stroke(-2,.8f,-1,-.7f,lit);Stroke(2,.8f,1,-.7f,lit);
                    Stroke(-1,-.7f,1,-.7f,lit);
                    for(int i=-1;i<=1;i++)
                    {
                        Stroke(i,1.5f,i+.26f,2.4f,Ice);
                        Stroke(i+.26f,2.4f,i,3.3f,Ice);
                    }
                }
                else if(design==1)
                {
                    Hoop(At(0,1.12f),r,1.77f,.2f,lit,24);
                    Hoop(At(0,1.12f),r,.68f,.29f,Honey,16);
                    Stroke(.6f,2.15f,1.15f,2.49f,Ice);
                    Stroke(.85f,1.88f,1.34f,2.18f,Ice);
                }
                else if(design==2)
                {
                    Stroke(-1.9f,-.5f,-.5f,2.6f,lit,.2f);
                    Stroke(-.5f,2.6f,.94f,-.5f,lit,.2f);
                    Stroke(-.19f,.18f,1.23f,2.7f,Ice,.15f);
                    Stroke(1.23f,2.7f,2.16f,.65f,Ice,.15f);
                }
                else
                {
                    for(int j=0;j<3;j++)
                    {
                        float y=3-j*1.3f;
                        Stroke(-1.95f,y,0,y-.86f,lit,.19f);
                        Stroke(0,y-.86f,1.95f,y,lit,.19f);
                    }
                }
                string word=design==0?"RAMEN":design==1?"VINYL":design==2?"RIDGE":"METRO";
                Sign(word,At(0,-2.52f)+face*.16f,face,.152f,Ice);
            }
        }

        void Arcade(Vector3 front,Vector3 f,Vector3 outwards,int index,bool historic)
        {
            var lit=index%3==1?Pink:index%3==2?Honey:Mint;
            for(int j=-2;j<=2;j++)
            {
                var bay=front+f*(j*6.2f);
                bool warm=(index+j+6)%3!=1;
                var valance=bay+Up*4.83f-outwards*3.11f;
                for(int i=0;i<6;i++)
                {
                    var start=bay+Up*5.57f+f*(i-3)-outwards*.28f;
                    var end=valance+f*(i-3);
                    var panel=Paint(i%2==1?"D8AF80":warm?"A7353C":"205165");
                    panel.Quad(start,end,end+f,start+f,true);
                    panel.Quad(end,end-Up*.46f,end+f-Up*.46f,end+f,true);
                }
                Solid(Steel,bay-f*2.95f-outwards*3+Up*2.25f,f,.21f,4.58f,.21f);
                if((index+j)%2==0)
                {
                    var machine=bay+f*2-outwards*2.2f;
                    Solid("632B42",machine+Up*1.34f,f,1,2.7f,1.24f);
                    Solid(Ice,machine+Up*1.85f-outwards*.51f,f,.02f,1.26f,1.05f,6);
                    for(int n=0;n<3;n++) Solid(n==1?Pink:Blue,machine+Up*(1.36f+.42f*n)-outwards*.55f,f,.04f,.18f,1.06f);
                }
            }
            for(int j=-1;j<=1;j++)
            {
                var balcony=front+f*(j*9.6f)+Up*(historic?8:9+index%3*2);
                Solid(Steel,balcony,f,3.2f,.25f,7.9f);
                Solid("202A42",balcony+Up*.64f-outwards*1.45f,f,.18f,1.13f,7.9f);
                Solid(lit,balcony+Up*1.21f-outwards*1.49f,f,.12f,.09f,7.9f,6);
                Solid("54607C",balcony+Up*1.89f+f*3-outwards*.61f,f,1.11f,1.14f,2);
            }
            if(!historic || index%3==0)
                StreetBlade(front+Up*(10.5f+index%3)-outwards*3.1f+f*10,f,outwards,index%2,lit);
        }

        void Cedar(Vector3 root,Vector3 f,float size)
        {
            Solid("44303B",root+Up*2,f,.57f,4,.57f);
            for(int j=0;j<3;j++)
            {
                float span=size*(.72f-.124f*j);
                Tier(root+Up*(1.8f+j*size*.44f),f,span,.12f,size*1.09f,6,j==1?"143D43":"18505A");
            }
        }
    }
}
