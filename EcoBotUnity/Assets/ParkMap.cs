using System.Collections.Generic;
using UnityEngine;

public partial class SavePark {
    Texture2D parkMap, mapDot;
    const int MapWidth=148, MapHeight=180;
    readonly List<Vector3>[] zones=new List<Vector3>[20];

    // Five columns and two bands on each bank. The inner bands follow the river.
    static int Zone(Vector3 p){
        int col=Mathf.Clamp(Mathf.FloorToInt((p.x+36)/14.4f),0,4);
        int row=p.z<River(p.x)?(p.z<-23?0:1):(p.z<29?2:3);
        return row*5+col;
    }

    void SurveyPark(){
        for(int i=0;i<zones.Length;i++)zones[i]=new List<Vector3>();
        var visited=new HashSet<Vector3>();
        var open=new Queue<Vector3>();
        var directions=new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back};
        var start=new Vector3(0,0,-33);
        open.Enqueue(start);
        visited.Add(start);
        while(open.Count>0){
            var p=open.Dequeue();
            foreach(var step in directions){
                var next=p+step;
                if(visited.Contains(next)||!Clear(next)||!Clear(p+step*.5f)||
                   (next-binSpot).sqrMagnitude<2)continue;
                visited.Add(next);
                open.Enqueue(next);
            }
            if(Mathf.Abs(p.x)>33||Mathf.Abs(p.z)>41||
               Mathf.Abs(p.z-River(p.x))<Width(p.x)+2||
               (p-binSpot).sqrMagnitude<9||InsideHut(p))continue;
            bool room=true;
            foreach(var bin in stations)if((p-bin).sqrMagnitude<25)room=false;
            foreach(var step in directions)if(!Clear(p+step*.5f)){room=false;break;}
            if(room)zones[Zone(p)].Add(p);
        }
        foreach(var bin in stations){
            bool reachable=false;
            foreach(var p in visited)if((p-bin).sqrMagnitude<=2.7f*2.7f){reachable=true;break;}
            if(!reachable)throw new System.InvalidOperationException("Inaccessible recycling station");
        }
        foreach(var zone in zones)if(zone.Count==0)
            throw new System.InvalidOperationException("A litter zone has no accessible ground.");
    }

    void ScatterLitter(List<GameObject> bag){
        var used=new List<Vector3>{binSpot};
        var order=new List<int>();
        for(int i=0;i<zones.Length;i++)if(i!=Zone(binSpot)&&i!=Zone(pos))order.Add(i);
        for(int i=order.Count-1;i>0;i--){
            int k=Random.Range(0,i+1);
            (order[k],order[i])=(order[i],order[k]);
        }
        order.Insert(0,Zone(pos));
        order.Add(Zone(binSpot));
        for(int i=0;i<target-1;i++){
            var zone=zones[order[i%order.Count]];
            float best=-1;
            Vector3 pick=zone[0];
            foreach(var p in zone){
                float gap=144;
                foreach(var other in used)gap=Mathf.Min(gap,(other-p).sqrMagnitude);
                // Keep the first pickup near the player. Vary the others each run.
                float value=i==0?1/(1+Mathf.Abs((p-pos).sqrMagnitude-5)):gap*Random.Range(.55f,1f);
                if(i==0&&p.z<=pos.z)continue;
                if(value>best){best=value;pick=p;}
            }
            used.Add(pick);
            int index=ChooseItem(bag,Zone(pick),target-1-i);
            var item=bag[index];
            bag.RemoveAt(index);
            totals[Kind(item.name)]++;
            pick.y=item.name.Contains("Cardboard")?.205f:.158f;
            item.transform.position=pick;
            item.transform.localScale=Vector3.one*1.28f;
            item.SetActive(true);
        }
    }

    void MakeParkMap(){
        parkMap=new Texture2D(MapWidth,MapHeight,TextureFormat.RGBA32,false);
        var pixels=new Color32[MapWidth*MapHeight];
        for(int y=0;y<MapHeight;y++)for(int x=0;x<MapWidth;x++){
            var p=new Vector3((x+.5f)*.5f-37,0,(y+.5f)*.5f-45);
            float radius=(p-plaza).magnitude;
            var color=new Color32(44,93,77,255);
            if(radius<15)color=new Color32(134,122,89,255);
            if(radius<3)color=new Color32(49,131,158,255);
            float bank=Mathf.Abs(p.z-River(p.x))-Width(p.x);
            if(bank<0)color=new Color32(30,100,139,255);
            else if(bank<1)color=new Color32(130,162,129,255);
            if(Bridge(p))color=new Color32(239,206,148,255);
            if(InsideHut(p))color=new Color32(221,102,85,255);
            pixels[y*MapWidth+x]=color;
        }
        foreach(var b in blocks){
            if(!Mathf.Approximately(b.y,.34f))continue;
            int cx=Mathf.RoundToInt((b.x+37)*2),cy=Mathf.RoundToInt((b.z+45)*2);
            for(int y=cy-3;y<=cy+3;y++)for(int x=cx-3;x<=cx+3;x++)
                if(x>=0&&x<MapWidth&&y>=0&&y<MapHeight&&(x-cx)*(x-cx)+(y-cy)*(y-cy)<=10)
                    pixels[y*MapWidth+x]=new Color32(26,66,55,255);
        }
        parkMap.SetPixels32(pixels);
        parkMap.Apply(false,true);
        mapDot=new Texture2D(32,32,TextureFormat.RGBA32,false);
        for(int y=0;y<32;y++)for(int x=0;x<32;x++){
            float alpha=Mathf.Clamp01(15.5f-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f)));
            mapDot.SetPixel(x,y,new Color(1,1,1,alpha));
        }
        mapDot.Apply(false,true);
    }

    void DrawParkMap(){
        float left=28,top=720-MapHeight-28;
        Box(left-6,top-30,MapWidth+12,MapHeight+36,navy);
        Text(left,top-29,96,25,"PARK MAP",14,mint);
        Text(left+119,top-29,26,25,"N",14,Color.white);
        GUI.DrawTexture(new Rect(left,top,MapWidth,MapHeight),parkMap);
        Vector2 Project(Vector3 p)=>new Vector2(left+MapWidth*.5f+2*p.x,top+MapHeight*.5f-2*p.z);
        void Dot(Vector2 point,float size,Color color){
            GUI.color=color;
            GUI.DrawTexture(new Rect(point.x-size/2,point.y-size/2,size,size),mapDot);
        }
        foreach(var item in litter){
            if(!item.activeSelf)continue;
            var point=Project(item.transform.position);
            if(item==nearest)Dot(point,12,Color.white);
            Dot(point,10,navy);
            Dot(point,7,CategoryColor(item.name));
        }
        GUI.color=Color.white;
        for(int i=0;i<stations.Length;i++){
            Vector2 b=Project(stations[i]);
            if(Returning&&load==i)Box(b.x-9,b.y-9,18,18,Color.white);
            Box(b.x-7,b.y-7,14,14,navy);
            Box(b.x-5,b.y-5,10,10,Tint(i));
            Box(b.x-3,b.y-3,6,2,navy);
        }
        var player=Project(pos);
        float angle=yaw*Mathf.Deg2Rad;
        Vector2 heading=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
        Dot(player,10,navy);
        Dot(player,7,Color.white);
        Dot(player+heading*6,5,navy);
        Dot(player+heading*6,3,Color.white);
        GUI.color=Color.white;
    }

    void CheckCoverage(){
        var occupied=new HashSet<int>();
        int count=0;
        foreach(var item in litter)if(item.activeSelf){
            count++;
            var p=item.transform.position;
            p.y=0;
            int zone=Zone(p);
            if(item!=packets&&!zones[zone].Contains(p))throw new System.Exception("Unreachable litter");
            occupied.Add(zone);
        }
        if(count!=target||occupied.Count!=Mathf.Min(target,zones.Length))
            throw new System.Exception("Incomplete litter coverage");
    }
}
