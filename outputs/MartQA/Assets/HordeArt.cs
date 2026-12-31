using UnityEngine;
using UnityEngine.Rendering;
namespace Offline3C {
internal sealed class HordeArt {
    // Six baked running poses, two outfits. Instanced blocks replace per-agent animators.
    const int Types=12;
    readonly Mesh[] poses=new Mesh[Types];
    readonly Matrix4x4[][] transforms=new Matrix4x4[Types][];
    readonly int[] count=new int[Types];
    readonly Material skin;
    readonly Texture2D palette;
    public HordeArt(Mesh cube,Material source){
        palette=new Texture2D(8,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        palette.SetPixels(new Color[]{new(.37f,.71f,.40f),new(.10f,.11f,.18f),new(.66f,.13f,.18f),
            new(.38f,.16f,.56f),new(1,.92f,.35f),new(.95f,.58f,.19f),new(.22f,.33f,.36f),Color.white});
        palette.Apply();
        skin=new Material(source){mainTexture=palette,color=Color.white,enableInstancing=true};
        for(int i=0;i<Types;i++){
            transforms[i]=new Matrix4x4[1023];
            var parts=new System.Collections.Generic.List<CombineInstance>();
            var colors=new System.Collections.Generic.List<Vector2>();
            void Piece(Vector3 p,Vector3 scale,float angle,int tint){
                parts.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,Quaternion.Euler(angle,0,0),scale)});
                for(int j=0;j<cube.vertexCount;j++)colors.Add(new Vector2((tint+.5f)/8,.5f));
            }
            float stride=Mathf.Sin(i*Mathf.PI/3);
            int shirt=i<6?2:3;
            Piece(new(0,.99f,.04f),new(.43f,.63f,.29f),17,shirt);
            Piece(new(0,1.48f,.18f),new(.39f,.39f,.4f),8,0);
            Piece(new(0,1.68f,.15f),new(.42f,.11f,.41f),8,1);
            Piece(new(0,1.39f,.385f),new(.2f,.06f,.03f),0,1);
            for(int sign=-1;sign<=1;sign+=2){
                float leg=sign*stride*38;
                Piece(new(sign*.095f,1.52f,.385f),new(.075f,.068f,.035f),0,4);
                var pelvis=new Vector3(sign*.12f,.75f,0);
                Piece(pelvis+Quaternion.Euler(leg,0,0)*Vector3.down*.36f,new(.176f,.74f,.20f),leg,1);
                float arm=-75-sign*stride*22;
                var shoulder=new Vector3(sign*.26f,1.2f,.115f);
                var extend=Quaternion.Euler(arm,0,0)*Vector3.down;
                Piece(shoulder+extend*.14f,new(.16f,.32f,.18f),arm,shirt);
                Piece(shoulder+extend*.48f,new(.136f,.4f,.14f),arm,0);
            }
            var mesh=poses[i]=new Mesh{name="Runner "+i};
            mesh.CombineMeshes(parts.ToArray());mesh.SetUVs(0,colors);
        }
    }
    Bounds drawBounds;
    public void Draw(int n,Vector2[] pos,Vector2[] facing,float[] y,float[] phase,float[] stun,Vector3 origin,bool[] support,float thickness, Bounds? cityBounds=null){

        drawBounds=cityBounds ?? new Bounds(origin+new Vector3(0,6,48),new Vector3(56,24,100));
        for(int i=0;i<n;i++){
            int id=(int)phase[i]%6+(i%2)*6;
            var f=facing[i];
            var rot=Quaternion.Euler(stun[i]>0?-46:0,Mathf.Atan2(f.x,f.y)*Mathf.Rad2Deg,0);
            var at=origin+new Vector3(pos[i].x,y[i]+.03f*Mathf.Abs(Mathf.Sin(phase[i])),pos[i].y);
            var scale=Vector3.one*(.92f+(i*23%15)*.01f);
            if(support[i]){
                // Fold the silhouette forward inside its reserved support layer.
                rot=Quaternion.Euler(52+(i%3)*6,Mathf.Atan2(f.x,f.y)*Mathf.Rad2Deg+(i%7-3)*8,0);
                scale=new Vector3(1,thickness*.75f,.63f);
                at=origin+new Vector3(pos[i].x,y[i]+thickness*.29f,pos[i].y)-rot*Vector3.forward*.01f;
                at-=new Vector3(f.x,0,f.y)*.36f;
            }
            transforms[id][count[id]++]=Matrix4x4.TRS(at,rot,scale);
            if(count[id]==1023)Flush(id);
        }
        for(int i=0;i<Types;i++)if(count[i]>0)Flush(i);
    }
    void Flush(int i){
        if(SystemInfo.supportsInstancing){
            var rp=new RenderParams(skin){worldBounds=drawBounds,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            Graphics.RenderMeshInstanced(rp,poses[i],0,transforms[i],count[i]);
        }else for(int k=0;k<count[i];k++)Graphics.DrawMesh(poses[i],transforms[i][k],skin,0);
        count[i]=0;
    }
    public void Dispose(){
        foreach(var mesh in poses)Object.Destroy(mesh);
        Object.Destroy(palette);Object.Destroy(skin);
    }
}
}







