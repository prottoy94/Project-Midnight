using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // Lettering for the street signs. The words are everyday trades, never a real
    // business. Characters are drawn once at start-up with fonts that Windows
    // already has, then stored as distance fields so neon tubes stay sharp.
    public static class CitySigns
    {
        public const int Cells=16, Cell=128, Spread=14;
        const float Em=100;   // pixels per character inside a cell

        // Hong Kong trades: congee, tea house, dried seafood, goldsmith, tailor.
        public static readonly string[] Harbour={
            "粥麵","冰室","茶餐廳","海味","藥房","金行","燒臘","涼茶","酒樓","旅館","書局","洋服",
            "鐘錶","裁縫","糖水","雲吞麵","影樓","唱片","戲院","士多","餅家","理髮","牙醫","茶莊",
            "火鍋","麵家","花店","眼鏡","電器","五金","米舖","玉器"};
        // Chinatown: roast meats, dim sum, herbal medicine, porcelain, silk, lanterns
        // and good wishes. Everyday words, with no name of a real shop.
        public static readonly string[] China={
            "燒鴨","點心","茶樓","中藥","包點","叉燒","餅店","海鮮","川味","麵館","參茸","瓷器",
            "絲綢","燈籠","書畫","古玩","豆花","月餅","腸粉","牛肉麵","小籠包","烏龍茶","普洱","龍井",
            "會館","武館","雙喜","平安","如意","福","春","唐人街"};
        // The guardians of the four gates.
        public static readonly string[] Guardians={"青龍","玄武","白虎","朱鳳"};
        // Boards at the nine bends of the hill road.
        public static readonly string[] Bends={"一彎","二彎","三彎","四彎","五彎","六彎","七彎","八彎","九彎"};
        // Tokyo back lanes: noodles, grilled skewers, public bath, second-hand clothes.
        public static readonly string[] Lane={
            "ラーメン","居酒屋","焼鳥","寿司","酒場","カラオケ","薬","本","喫茶","うどん","そば","時計",
            "花屋","銭湯","食堂","大衆酒場","ビール","ゲーム","ホテル","美容室","歯科","珈琲","餃子","古着",
            "写真","音楽","占い","天ぷら"};
        public static readonly string[] Latin={
            "CAFE","BAR","HOTEL","RAMEN","VINYL","TAILOR","ARCADE","CINEMA","PHARMACY","TEA","24H","NOODLES",
            "DENTAL","PHOTO","BOOKS","KARAOKE","GYM","CURRY","SUSHI","STUDIO","LOUNGE","BILLIARDS"};
        // Office names and a few single-purpose boards.
        public static readonly string[] Towers={"KAIYO","NORTH PIER","HALCYON","ORIEL","MERIDIAN","SORANO","TIDEMARK","EASTLIGHT"};
        public static readonly string[] Boards={"駐車場","営業中","電車","TRAM","TAXI","P","YORUMI","OPEN","FERRY","夜市","小吃","GLASS MILE","1234567890"};

        // Ridge Heights: hill path, stone steps, harbour view, footbridge.
        public static readonly string[] Heights={"山道","石階","觀海台","行人天橋"};
        // Akari Pass: the pass, tea house, rest stop, shrine, mountain vegetables.
        public static readonly string[] Pass={"あかり峠","茶屋","休憩所","神社","山菜そば"};

        // The harbour and the airport: warehouse, pier, containers, cold store, waterfront,
        // departures, arrivals, airport, terminal building and bus.
        public static readonly string[] Port={"貨倉","碼頭","貨櫃","冷藏","海濱","出發","到達","航空","機場","巴士"};
        // Expressway boards: bay shore, loop, exit and airport.
        public static readonly string[] Expressway={"湾岸","環状","出口","空港"};

        // Cyberpunk District: cyberspace, future, dream, the city that never sleeps, city in the air.
        // With these seven new characters the sheet is full.
        public static readonly string[] Future={"電脳","未来","夢","不夜城","薬","酒場","音楽","ゲーム","ラーメン","ホテル","空中都市","カラオケ",
            "電車","食堂","夜市","時計","写真","美容室","火","ビール"};
        public static readonly string[] Synth={"SYNTH","CHROME","UPLINK","VOID","DREAM","MEMORY","DATA","OPEN","24H","ARCADE","LOUNGE"};

        static readonly Dictionary<char,int> slots=new Dictionary<char,int>();
        static readonly float[] advance=new float[Cells*Cells];
        static readonly int Sheet=Shader.PropertyToID("_SignSheet");
        static Texture2D sheet;

        static CitySigns()
        {
            foreach(var list in new[]{Harbour,Lane,Latin,Towers,Boards,China,Guardians,Bends,Heights,Pass,Port,Expressway,Future,Synth})
                foreach(string word in list)
                    foreach(char c in word)
                    {
                        if(c==' ' || slots.ContainsKey(c)) continue;
                        int id=slots.Count+1;
                        slots[c]=id;
                        advance[id]=Wide(c)?1:.72f;
                    }
        }

        public static int Count=>slots.Count;
        static bool Wide(char c)=>c>0x2E7F;
        public static int Slot(char c)=>slots.TryGetValue(c,out int id)?id:0;
        public static float Advance(char c)=>c==' '?.34f:advance[Slot(c)];
        public static float Length(string word)
        {
            float sum=0;
            foreach(char c in word) sum+=Advance(c);
            return sum;
        }

        static string Pick(string[] installed,params string[] names)
        {
            foreach(string name in names) if(System.Array.IndexOf(installed,name)>=0) return name;
            return names[names.Length-1];
        }

        public static void Prepare()
        {
            if(sheet || SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) return;
            const int size=Cells*Cell;
            var installed=Font.GetOSInstalledFontNames();
            string chinese=Pick(installed,"Microsoft JhengHei","Microsoft YaHei","SimSun","Arial");
            string japanese=Pick(installed,"Yu Gothic","Meiryo","MS Gothic",chinese);
            string roman=Pick(installed,"Bahnschrift","Franklin Gothic Medium","Arial");
            var kana=new HashSet<char>();
            foreach(string word in Lane) foreach(char c in word) kana.Add(c);
            foreach(string word in new[]{Boards[0],Boards[1]}) foreach(char c in word) kana.Add(c);
            foreach(string word in Pass) foreach(char c in word) kana.Add(c);
            foreach(string word in Expressway) foreach(char c in word) kana.Add(c);
            foreach(string word in Future) foreach(char c in word) kana.Add(c);
            foreach(string word in Harbour) foreach(char c in word) kana.Remove(c);
            foreach(string word in China) foreach(char c in word) kana.Remove(c);
            foreach(string word in Guardians) foreach(char c in word) kana.Remove(c);
            foreach(string word in Bends) foreach(char c in word) kana.Remove(c);
            foreach(string word in Heights) foreach(char c in word) kana.Remove(c);
            foreach(string word in Port) foreach(char c in word) kana.Remove(c);

            var target=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var before=RenderTexture.active;
            RenderTexture.active=target;
            GL.Clear(false,true,Color.clear);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,size,0,size);
            int missing=0;
            for(int face=0;face<3;face++)
            {
                var text=new System.Text.StringBuilder();
                foreach(char c in slots.Keys)
                    if((!Wide(c)?2:kana.Contains(c)?1:0)==face) text.Append(c);
                int px=face==2?112:98;
                var font=Font.CreateDynamicFontFromOSFont(face==0?chinese:face==1?japanese:roman,px);
                string letters=text.ToString();
                font.RequestCharactersInTexture(letters,px,FontStyle.Bold);
                var ink=new Material(font.material);
                ink.mainTexture=font.material.mainTexture;
                ink.color=Color.white;
                ink.SetPass(0);
                float middle=0;
                if(face==2 && font.GetCharacterInfo('H',out var cap,px,FontStyle.Bold)) middle=(cap.minY+cap.maxY)*.5f;
                GL.Begin(GL.QUADS);
                GL.Color(Color.white);
                foreach(char c in letters)
                {
                    if(!font.GetCharacterInfo(c,out var glyph,px,FontStyle.Bold)) { missing++;continue; }
                    int id=slots[c];
                    float x=(id%Cells+.5f)*Cell,y=(id/Cells+.5f)*Cell;
                    if(face==2) advance[id]=glyph.advance/Em;
                    x-=face==2?glyph.advance*.5f:(glyph.minX+glyph.maxX)*.5f;
                    y-=face==2?middle:(glyph.minY+glyph.maxY)*.5f;
                    GL.TexCoord(glyph.uvBottomLeft);GL.Vertex3(x+glyph.minX,y+glyph.minY,0);
                    GL.TexCoord(glyph.uvTopLeft);GL.Vertex3(x+glyph.minX,y+glyph.maxY,0);
                    GL.TexCoord(glyph.uvTopRight);GL.Vertex3(x+glyph.maxX,y+glyph.maxY,0);
                    GL.TexCoord(glyph.uvBottomRight);GL.Vertex3(x+glyph.maxX,y+glyph.minY,0);
                }
                GL.End();
                Object.Destroy(ink);
                Object.Destroy(font);
            }
            GL.PopMatrix();
            var read=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
            read.ReadPixels(new Rect(0,0,size,size),0,0,false);
            read.Apply(false);
            RenderTexture.active=before;
            RenderTexture.ReleaseTemporary(target);
            var ink32=read.GetPixels32();
            Object.Destroy(read);
            var field=new byte[size*size];
            Parallel.For(1,slots.Count+1,id=>Distance(ink32,field,size,id%Cells*Cell,id/Cells*Cell));
            sheet=new Texture2D(size,size,TextureFormat.R8,true,true)
                {name="Sign sheet",filterMode=FilterMode.Trilinear,anisoLevel=8,wrapMode=TextureWrapMode.Clamp};
            sheet.SetPixelData(field,0);
            sheet.Apply(true,true);
            Shader.SetGlobalFloat("_SignCount",Count);
            Shader.SetGlobalTexture(Sheet,sheet);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            int filled=0;
            for(int i=0;i<field.Length;i++) if(field[i]>127) filled++;
            Debug.Log($"SIGN SHEET characters={slots.Count} missing={missing} ink={filled*100f/(slots.Count*Cell*Cell):F1}% fonts={chinese}/{japanese}/{roman}");
#endif
        }

        // Exact distance to the edge of each character, both inside and outside.
        static void Distance(Color32[] ink,byte[] field,int size,int left,int low)
        {
            const float far=1e8f;
            var outer=new float[Cell*Cell];
            var inner=new float[Cell*Cell];
            for(int y=0;y<Cell;y++)
                for(int x=0;x<Cell;x++)
                {
                    float a=ink[(low+y)*size+left+x].r/255f;
                    int i=y*Cell+x;
                    float gap=Mathf.Max(0,.5f-a),depth=Mathf.Max(0,a-.5f);
                    outer[i]=a>=1?0:a<=0?far:gap*gap;
                    inner[i]=a>=1?far:a<=0?0:depth*depth;
                }
            Spreading(outer);
            Spreading(inner);
            for(int y=0;y<Cell;y++)
                for(int x=0;x<Cell;x++)
                {
                    int i=y*Cell+x;
                    float d=Mathf.Sqrt(inner[i])-Mathf.Sqrt(outer[i]);
                    field[(low+y)*size+left+x]=(byte)Mathf.Clamp(Mathf.RoundToInt(127.5f+127.5f*d/Spread),0,255);
                }
        }

        static void Spreading(float[] grid)
        {
            var line=new float[Cell];
            var place=new int[Cell];
            var edge=new float[Cell+1];
            for(int pass=0;pass<2;pass++)
                for(int k=0;k<Cell;k++)
                {
                    int start=pass==0?k:k*Cell,step=pass==0?Cell:1;
                    for(int i=0;i<Cell;i++) line[i]=grid[start+i*step];
                    int top=0;
                    place[0]=0;edge[0]=-1e20f;edge[1]=1e20f;
                    for(int i=1;i<Cell;i++)
                    {
                        float s;
                        while(true)
                        {
                            int r=place[top];
                            s=(line[i]-line[r]+(float)(i*i-r*r))/(2*(i-r));
                            if(s>edge[top] || top==0) break;
                            top--;
                        }
                        if(s>edge[top]) top++;
                        place[top]=i;edge[top]=top==0?-1e20f:s;edge[top+1]=1e20f;
                    }
                    top=0;
                    for(int i=0;i<Cell;i++)
                    {
                        while(edge[top+1]<i) top++;
                        int r=place[top];
                        grid[start+i*step]=line[r]+(i-r)*(i-r);
                    }
                }
        }
    }
}
