using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        sealed partial class MarketBuilder
        {
            static readonly string[] ShopNames={"UDON","KOME","TAPE","MORI","BENTO","CAFE","MISO","TEA",
                "STUDIO","KADO","PRESS","NOODLES","CYCLE","SHIO","MINI MART","RECORDS"};

            // Windows sit behind the piers. A human-height doorway, low sill,
            // suspended light and projecting fascia give the shops their scale.
            void ShopRow()
            {
                var style=lot.Style;
                bool transit=style==MarketStyle.Station;
                bool wood=style==MarketStyle.TeaHouse;
                int bays=transit?3:style==MarketStyle.Hotel?4:5;
                float pitch=(lot.Width-.85f)/bays;
                for(int j=0;j<bays;j++)
                {
                    float x=(j-(bays-1)*.5f)*pitch;
                    int k=seed*11+j*3;
                    bool closed=!transit && j!=bays/2 && k%7==3;
                    int accent=wood?Amber:transit?Jade:Lightbox[(k/3)%5];
                    int store=(k+2*j+seed/3)%ShopNames.Length;
                    string name=j==bays/2?lot.Name:ShopNames[store];
                    bool diner=!transit && (j==bays/2?wood:store==0 || store==4 || store==5 ||
                        store==6 || store==7 || store==11);
                    int frame=wood?0x5D3628:transit?Iron:Enamel[k%5];
                    int fill=transit?0xC8EAE1:diner?0xFFB665:Glass[k%5];
                    float w=pitch-.32f;
                    float entry=x-w*.5f+1.02f;
                    if(closed)
                    {
                        Pane(x,1.65f,.006f,w,3,0x897B74,Shutter);
                        Box(Ink,Alloy,x,.29f,.04f,w,.13f,.16f);
                    }
                    else
                    {
                        Pane(x,1.78f,0,w,3.26f,fill,diner?Dining:transit?Room:Display,k);
                        Box(frame,wood?Timber:Alloy,x,.395f,.08f,w,.5f,.28f);
                        Box(Iron,Alloy,x,.68f,.21f,w,.074f,.25f);
                        int frames=transit?6:3;
                        for(int t=1;t<frames;t++)
                            Box(Ink,Alloy,x+(t/(float)frames-.5f)*w,1.89f,.045f,.072f,2.82f,.114f);
                        Box(Ink,Alloy,x,2.78f,.047f,w,.091f,.115f);
                        float door=MarketLot.Door;
                        Box(Ink,Alloy,entry,.16f+door*.5f,.245f,1.35f,door,.17f);
                        Pane(entry,.16f+door*.5f,.34f,1.16f,door-.14f,fill,Room,k+410);
                        Box(Bronze,Alloy,entry+.39f,1.18f,.415f,.048f,.58f,.082f,true);
                        Box(Cream,Light,x,3.02f,.69f,w*.8f,.054f,.065f);
                        if(!transit && k%3==0)
                        {
                            // Short split curtains hanging in front of the entrance.
                            for(int t=0;t<4;t++)
                                Box(frame,Timber,entry+(t-1.5f)*.43f,2.48f,.82f,.413f,.73f,.042f);
                        }
                    }
                    Box(frame,wood?Timber:Alloy,x,3.84f,.57f,w+.18f,1.15f,1.34f);
                    Box(accent,Light,x,4.42f,1.27f,w+.15f,.065f,.075f);
                    LettersOn(At(x,3.87f,1.276f),lot.Face,name,Mathf.Min(.107f,(w-.43f)/(6*name.Length)),closed?0xAE9780:wood?Cream:accent);
                    if(!closed && diner)
                        for(int t=1;t<=2;t++)
                        {
                            float offset=x+(t-1.53f)*w*.31f+.71f;
                            Box(Bronze,Alloy,offset,2.73f,.42f,.022f,.87f,.022f);
                            Lantern(offset,2.18f,.42f,.38f,.56f,k%2==0?Amber:Rose);
                        }
                    if(wood || (k%4==1 && !transit))
                    {
                        var awning=At(x,3.53f,1.18f);
                        var side=lot.Across*(pitch*.495f);
                        var lip=awning+lot.Face*1.3f-Up*.57f;
                        shell.Quad(awning-side,awning+side,lip+side,lip-side,true);
                        shell.Coat(wood?0x47545A:frame,wood?RoofTile:Alloy);
                        Box(frame,Alloy,x,2.88f,2.46f,pitch-.025f,.21f,.12f);
                        Box(0xEAD7AA,Alloy,x,2.82f,2.53f,pitch-.025f,.048f,.04f);
                        Lantern(x+w*.39f,2.47f,1.94f,.49f,.77f,k%2==0?Rose:Amber);
                    }
                    else
                    {
                        Box(Iron,Alloy,x,3.22f,1.18f,pitch-.018f,.21f,2.48f);
                        Box(accent,Light,x,3.22f,2.44f,pitch-.018f,.073f,.067f);
                        Box(frame,wood?Timber:Cement,x-w*.5f,1.65f,1.97f,.28f,3.15f,.32f);
                        Box(Iron,Alloy,x-w*.5f,.51f,1.97f,.38f,.74f,.42f);
                    }
                    Box(Iron,Alloy,x-pitch*.5f,2.36f,.19f,.21f,4.5f,.55f);
                    int first=shell.Count,small=trim.Count;
                    ShopDetails(x,w,k,j,closed,diner,transit,accent);
                    shell.CheckFit(first,lot);
                    trim.CheckFit(small,lot);
                    if(!closed)
                    {
                        lamps.Glow(At(x,2.5f,1.7f),fill,transit?6:4.2f,13);
                        // Light pools on the walkway, evaluated on the local plane.
                        var front=At(x,.215f,3.3f);
                        var back=At(x,.215f,.06f);
                        var side=lot.Across*(w*.5f);
                        shell.Quad(front-side,front+side,back+side,back-side,true);
                        shell.Coat(fill,Ground,k);
                    }
                }
            }

            // Reuse the project letter grid, batched into the wall mesh.
            void LettersOn(Vector3 p,Vector3 n,string text,float cell,int colour)
            {
                var axis=Vector3.Cross(n,Up);
                var left=p-axis*(3*text.Length-.5f)*cell+Up*3.5f*cell;
                for(int i=0;i<text.Length;i++)
                {
                    if(text[i]==' ') continue;
                    string rows=Letters[text[i]-'A'];
                    for(int x=0;x<5;x++)
                    {
                        int bits=System.Convert.ToInt32(rows.Substring(x*2,2),16);
                        for(int y=0;y<7;y++)
                        {
                            if((bits&(1<<y))==0) continue;
                            int end=y+1;
                            while(end<7 && (bits&(1<<end))!=0) end++;
                            var a=left+axis*((6*i+x)*cell)-Up*(y*cell);
                            var b=a+axis*cell;
                            var drop=Up*((end-y)*cell);
                            shell.Quad(a,b,b-drop,a-drop);
                            y=end;
                        }
                    }
                }
                shell.Coat(colour,Light);
            }

            // Original monoline glyphs in a 10 by 10 em square.
            static readonly string[] Words={"月光","山水","本屋","月見","東口"};
            static string Strokes(char c)
            {
                switch(c)
                {
                    case '夜':return "4051 0292 3215 2429 6346 5484755849 566799 6566";
                    case '市':return "4051 0282 18148488 5259";
                    case '食':return "045094 5152 232937 23838626 2484 567899 8777";
                    case '花':return "0191 3032 6062 4316 3539 63698896 6584";
                    case '茶':return "0191 3032 6062 064396 2777 5559 3819 7899";
                    case '月':return "192621818969 2484 2787";
                    case '光':return "5054 1133 9073 0585 44472909 65697899";
                    case '山':return "5058 13188883";
                    case '水':return "505939 03332609 5381 5488";
                    case '本':return "0393 5059 433518 637598 2777";
                    case '屋':return "192621818323 2484 4456357596 3777 5659 2999";
                    case '見':return "2127878121 2383 2585 373819 67698998";
                    case '東':return "0191 5059 1316868313 1484 4619 6699";
                    default:return "1118888111";
                }
            }
            void Glyph(Vector3 origin,Vector3 normal,char letter,float size,int colour)
            {
                var axis=Vector3.Cross(normal,Up);
                foreach(string run in Strokes(letter).Split(' '))
                {
                    Vector3 Point(int k)=>origin+(axis*(run[k]-'0'-4.5f)+Up*(4.5f-(run[k+1]-'0')))*(size/10);
                    for(int i=0;i+3<run.Length;i+=2)
                    {
                        var a=Point(i);var b=Point(i+2);
                        var dir=(b-a).normalized*size*.038f;
                        var w=Vector3.Cross(normal,dir);
                        shell.Quad(a-dir-w,a-dir+w,b+dir+w,b+dir-w,true);
                    }
                }
                shell.Coat(colour,Light);
            }

            void NameBoard()
            {
                bool station=lot.Style==MarketStyle.Station;
                float x=lot.Width*(seed%2==0?.33f:-.33f);
                float y=lot.Style==MarketStyle.TeaHouse?7.39f:8.55f+seed%3*.86f;
                int colour=lot.Style==MarketStyle.TeaHouse?0xFF7347:station?Jade:Lightbox[seed%5];
                string word=station?Words[4]:Words[seed%4];
                const float z=2.17f;
                // Brackets stand clear of the balconies. Both approaches see
                // correctly oriented lettering on the two sides of the blade.
                Box(Ink,Alloy,x,y,z,.32f,5.71f,2.19f);
                lamps.Glow(At(x,y,z+1.6f),colour,9,20);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(Iron,Alloy,x,y+side*2.35f,.1f,.16f,.13f,2.44f);
                    Box(colour,Light,x,y+side*2.74f,z,.355f,.06f,2.21f);
                    Box(colour,Light,x,y,z+side*1.03f,.355f,5.45f,.058f);
                    var normal=lot.Across*side;
                    var origin=At(x+side*.181f,y,z);
                    Glyph(origin+Up*1.31f,normal,word[0],1.64f,colour);
                    Glyph(origin-Up*.62f,normal,word[1],1.64f,colour);
                    LettersOn(origin-Up*2.1f,normal,lot.Name,Mathf.Min(.052f,1.78f/(6*lot.Name.Length)),Cream);
                }
            }

            public void Strings(Street street)
            {
                // Each cable terminates inside the facing walls. Stop before
                // the flyover, where the north shop row gives way to piers.
                var axis=street.Line;
                for(int d=MarketLayout.RowStart+MarketLayout.Pitch;d<axis.Length-(street.Id=="DE"?255:130);d+=3*MarketLayout.Pitch)
                {
                    lot=new MarketLot(axis.At(d),Vector3.Cross(axis.Side(d),Up),0,0,0,0,"",0);
                    float Height(float x)=>7.93f+.0071f*x*x;
                    for(int j=-8;j<8;j++)
                    {
                        float x=j*2.45f;
                        var a=At(x,Height(x),0);
                        var b=At(x+2.45f,Height(x+2.45f),0);
                        shell.Quad(a,b,b-Up*.058f,a-Up*.058f,true);
                        shell.Coat(Ink,Alloy);
                        if(j>-7 && j<7)
                        {
                            Lantern(x,Height(x)-.425f,0,.55f,.82f,j%2==0?0xFF6137:Amber);
                            if(j%3==0) lamps.Glow(At(x,Height(x)-.9f,0),0xFF8A4A,3.2f,14);
                        }
                    }
                }
            }

            void Lantern(float x,float y,float z,float width,float height,int rgb)
            {
                var p=At(x,y,z);
                for(int i=0;i<10;i++)
                {
                    Vector3 Edge(float t)=>Quaternion.AngleAxis(t*36,Up)*lot.Face*(width*.5f);
                    var a=Edge(i);var b=Edge(i+1);
                    var u=Up*height;
                    shell.Quad(p+a-u*.31f,p+a+u*.31f,p+b+u*.31f,p+b-u*.31f,true);
                    shell.Quad(p+a+u*.31f,p+a*.65f+u*.5f,p+b*.65f+u*.5f,p+b+u*.31f,true);
                    shell.Quad(p+a-u*.31f,p+b-u*.31f,p+b*.65f-u*.5f,p+a*.65f-u*.5f,true);
                }
                shell.Coat(rgb,Paper);
                for(int sign=-1;sign<=1;sign+=2)
                    Box(Ink,Alloy,x,y+sign*height*.5f,z,width*.48f,height*.081f,width*.48f);
            }
        }
    }
}
