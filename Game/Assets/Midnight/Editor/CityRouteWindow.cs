using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Midnight.Editor
{
    public sealed class CityRouteWindow : EditorWindow
    {
        const string FilePath="Assets/Midnight/Content/Resources/CityEvents.json";
        EventSpec draft;
        Course preview;
        string status;
        int index;
        CityBook book;

        [MenuItem("Midnight/City/Route editor")]
        public static void Open() => GetWindow<CityRouteWindow>("City routes");

        void OnEnable()
        {
            minSize=new Vector2(675,715);
            book=CityBook.Load();
            LoadEvent(0);
        }

        void LoadEvent(int i)
        {
            index=i;
            draft=JsonUtility.FromJson<EventSpec>(JsonUtility.ToJson(book.events[i]));
            Refresh();
        }

        void Refresh()
        {
            preview=null;
            try
            {
                preview=QuayRoute.Validate(draft);
                status=$"{preview.Length:F1} metres per traversal, {preview.Gates} gates, {preview.Splits.Count} splits";
            }
            catch(ArgumentException e) { status=e.Message; }
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Inspect an event or compose a new route",EditorStyles.boldLabel);
            int i=EditorGUILayout.Popup("Load",index,Array.ConvertAll(book.events,s=>s.id+"   "+s.title));
            if(i!=index) LoadEvent(i);
            EditorGUI.BeginChangeCheck();
            draft.id=EditorGUILayout.TextField("New ID",draft.id);
            draft.title=EditorGUILayout.TextField("Name",draft.title);
            var formats=new[]{"Circuit","Sprint","Trial"};
            draft.format=formats[EditorGUILayout.Popup("Format",Array.IndexOf(formats,draft.format),formats)];
            draft.laps=draft.format=="Circuit"?EditorGUILayout.IntSlider("Laps",draft.laps,1,5):1;
            if(draft.format=="Trial")
            {
                draft.rivals=0;
                draft.gold=EditorGUILayout.FloatField("Gold (seconds)",draft.gold);
            }
            else draft.rivals=EditorGUILayout.IntSlider("Rivals",Math.Max(1,draft.rivals),1,3);
            EditorGUILayout.LabelField("Path",draft.path);
            EditorGUILayout.BeginHorizontal();
            for(char node='A';node<=CityRoads.Last;node++)
            {
                if(node=='N') { EditorGUILayout.EndHorizontal(); EditorGUILayout.BeginHorizontal(); }
                using(new EditorGUI.DisabledScope(!QuayRoute.CanAppend(draft.path,node)))
                    if(GUILayout.Button(new GUIContent(node.ToString(),CityRoads.Name(node)))) { draft.path+=node; GUI.changed=true; }
            }
            if(GUILayout.Button("Undo") && draft.path.Length>0) { draft.path=draft.path.Substring(0,draft.path.Length-1); GUI.changed=true; }
            if(GUILayout.Button("Clear")) { draft.path=""; GUI.changed=true; }
            EditorGUILayout.EndHorizontal();
            if(EditorGUI.EndChangeCheck()) Refresh();
            Rect box=GUILayoutUtility.GetRect(460,340);
            EditorGUI.DrawRect(box,new Color(.03f,.045f,.1f));
            var world=CityRoads.MapBounds;
            Vector3 Plot(Vector3 p)=>new Vector3(box.x+box.width*(p.x-world.xMin)/world.width,
                box.y+box.height*(world.yMax-p.z)/world.height,0);
            Handles.BeginGUI();
            Color old=Handles.color;
            foreach(var link in CityRoads.Links)
            {
                Handles.color=link.Level==Deck.Street?Color.gray:new Color(.7f,.42f,.99f);
                Handles.DrawAAPolyLine(2,Array.ConvertAll(link.Line.Points,Plot));
            }
            if(preview!=null)
            {
                Handles.color=Color.cyan;
                Handles.DrawAAPolyLine(3,Array.ConvertAll(preview.Line.Points,Plot));
                for(float m=110;m<preview.Length;m+=280)
                {
                    var centre=Plot(preview.At(m));
                    var f=(Plot(preview.At(m+4))-centre).normalized;
                    var n=new Vector3(-f.y,f.x,0);
                    Handles.DrawAAPolyLine(3,centre-f*6+n*5,centre,centre-f*6-n*5);
                }
            }
            Handles.color=old;
            Handles.EndGUI();
            for(char node='A';node<=CityRoads.Last;node++)
            {
                var p=Plot(CityRoads.Node(node));
                EditorGUI.DrawRect(new Rect(p.x-9,p.y-9,18,18),Color.black);
                GUI.Label(new Rect(p.x-6,p.y-10,21,21),new GUIContent(node.ToString(),CityRoads.Name(node)),EditorStyles.whiteMiniLabel);
            }
            EditorGUILayout.HelpBox(status,MessageType.Info);
            using(new EditorGUI.DisabledScope(preview==null))
            {
                if(GUILayout.Button("Simulate driver and rival lines"))
                {
                    try { status=Simulate(); }
                    catch(Exception ex) { status=ex.Message; }
                }
                using(new EditorGUI.DisabledScope(Array.Exists(book.events,e=>e.id==draft.id)))
                {
                    if(GUILayout.Button("Append as new quick race"))
                    {
                        try { Append(); }
                        catch(Exception ex) { status=ex.Message; }
                    }
                }
            }
        }

        string Simulate()
        {
            float seconds=QuayRoute.Simulate(preview,-2.8f);
            for(int k=0;k<draft.rivals;k++)
                QuayRoute.Simulate(preview,new[]{2.8f,-7.3f,7.3f}[k],book.pace[1]);
            return $"Simulated driver {seconds:F1} s. Run the Windows physics checks before accepting the route.";
        }

        void Append()
        {
            Simulate();
            var fresh=JsonUtility.FromJson<CityBook>(File.ReadAllText(FilePath));
            if(Array.Exists(fresh.events,e=>e.id==draft.id)) throw new InvalidOperationException("ID is already in use.");
            Array.Resize(ref fresh.events,fresh.events.Length+1);
            fresh.events[fresh.events.Length-1]=draft;
            File.WriteAllText(FilePath,JsonUtility.ToJson(fresh,true));
            AssetDatabase.ImportAsset(FilePath);
            book=fresh;
            LoadEvent(book.events.Length-1);
        }
    }
}
