using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Offline3C;
public static class LabBuild{
    static Material Mat(string name,string hex){
        var path="Assets/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}
        ColorUtility.TryParseHtmlString("#"+hex,out Color color);
        mat.color=color;mat.SetFloat("_Glossiness",.1f);EditorUtility.SetDirty(mat);return mat;
    }
    static GameObject Box(string n,Vector3 pos,Vector3 size,Material mat){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=n;g.transform.position=pos;g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=mat;return g;
    }
    [MenuItem("Stride/New test course")]
    public static void Make(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var blue=Mat("Harbor","233954");var orange=Mat("Citrus","FF6737");var white=Mat("Cloud","E9F2EF");
        var mint=Mat("Mint","38D7B5");var slate=Mat("Slate","627F94");
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.15f;
        sun.transform.rotation=Quaternion.Euler(48,-32,0);sun.shadows=LightShadows.Soft;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.72f,.78f);
        var cam=new GameObject("Eyes").AddComponent<Camera>();cam.fieldOfView=67;cam.nearClipPlane=.035f;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.48f,.8f,1);
        cam.transform.position=new Vector3(0,1.7f,0);
        Box("Sprint",new(0,-.5f,16),new(4,1,46),slate);
        Box("Recovery",new(0,-4,16),new(60,1,65),blue);
        for(int i=0;i<19;i++){
            Box("2m",new(1.7f,.001f,2*i),new(.56f,.005f,.08f),white);
            Box("Dash",new(-1.75f,.001f,2*i),new(.12f,.005f,1.3f),mint);
        }
        Box("Start deck",new(0,-.5f,-1),new(18,1,8),slate);
        var wallRig=new GameObject("Breach station");
        var deck=Box("Runout",new(10.5f,-.5f,0),new(4.4f,1,8),slate);
        deck.transform.SetParent(wallRig.transform);
        var panel=new GameObject("Panel").AddComponent<BreakPanel>();
        panel.transform.SetParent(wallRig.transform);
        panel.transform.position=new(10.5f,0,0);
        var pad=Box("Heavy runout",new(-10.5f,-.5f,0),new(4.4f,1,8),slate);
        pad.transform.SetParent(wallRig.transform);
        var thick=new GameObject("Heavy panel").AddComponent<BreakPanel>();
        thick.thick=true;thick.transform.SetParent(wallRig.transform);
        thick.transform.position=new(-10.5f,0,0);
        thick.intact=slate;thick.chipped=blue;thick.stripe=mint;
        panel.intact=white;panel.chipped=blue;panel.stripe=orange;
        PrefabUtility.SaveAsPrefabAsset(wallRig,"Assets/Resources/BreachStation.prefab");
        Object.DestroyImmediate(wallRig);
        var street=new GameObject("ChaseStreet");
        void StreetBox(string name,Vector3 center,Vector3 size,Material mat,bool solid=true){
            var block=Box(name,center,size,mat);block.transform.SetParent(street.transform);
            if(!solid)Object.DestroyImmediate(block.GetComponent<Collider>());
        }
        StreetBox("Street",new(0,-.5f,48),new(48,1,96),slate);
        for(int s=-1;s<=1;s+=2){
            StreetBox("Side",new(s*24,2,48),new(1,4,96),blue);
            StreetBox("Barrier arcade",new(s*8,2.5f,52.25f),new(12,5,.5f),white);
            StreetBox("Barrier tower",new(s*20,4,52.25f),new(8,8,6.5f),blue);
            StreetBox("Barrier block",new(s*10,3,65),new(8,6,8),blue);
            StreetBox("Barrier turn",new(s*17,2.5f,76),new(13,5,5),white);
            StreetBox("Perch",new(s*4,.8f,70),new(4,1.6f,5),orange);
            StreetBox("Exit",new(s*5,3.5f,87),new(.6f,7,.6f),mint);
            for(int j=0;j<12;j++){
                float h=6+(j*13+3*s)%11;
                StreetBox("Sky",new(s*27,h*.5f,j*8+3),new(6,h,7),j%2==0?white:blue);
            }
            for(int k=0;k<15;k++)StreetBox("Line",new(s*1.65f,.005f,40+k*3),new(.11f,.01f,1.45f),mint,false);
        }
        StreetBox("Header",new(0,4,52.25f),new(4,2,.5f),orange);
        StreetBox("Barrier median",new(0,2,79),new(8,4,2),orange);
        StreetBox("Finish",new(0,7,87),new(10.6f,.8f,.7f),mint);
        StreetBox("Exit line",new(0,.01f,87),new(10,.02f,1),mint,false);
        StreetBox("End",new(0,2,96),new(48,4,1),blue);
        StreetBox("Start",new(0,2,0),new(48,4,1),blue);
        var partition=new GameObject("Shortcut").AddComponent<BreakPanel>();
        partition.transform.SetParent(street.transform);partition.transform.position=new(0,0,52.25f);
        partition.intact=white;partition.chipped=blue;partition.stripe=orange;
        PrefabUtility.SaveAsPrefabAsset(street,"Assets/Resources/ChaseStreet.prefab");
        Object.DestroyImmediate(street);
        var rack=new GameObject("Grip course");
        void Block(string name,Vector3 pos,Vector3 size,Material color,bool solid=true){
            var obj=Box(name,pos,size,color);
            obj.transform.SetParent(rack.transform);
            if(!solid)Object.DestroyImmediate(obj.GetComponent<Collider>());
        }
        Block("Apron",new(0,-.5f,-6),new(18,1,2),slate);
        for(int i=0;i<4;i++){
            float x=6-i*4,h=new[]{1.55f,2.05f,2.65f,2.1f}[i];
            Block("Grip "+h,new(x,h/2,-8.5f),new(3.35f,h,3),blue);
            Block("Lip",new(x,h-.06f,-6.99f),new(3.35f,.12f,.025f),i==3?orange:mint,false);
            if(i==3)Block("Low ceiling",new(x,h+1.15f,-8.5f),new(3.35f,.25f,3),orange);
            for(int j=0;j<=i;j++)Block("Stripe",new(x+(j-i*.5f)*.24f,.38f,-6.99f),new(.115f,.48f,.025f),white,false);
        }
        Block("Traverse deck",new(0,-.5f,-13),new(16,1,6),slate);
        Block("Traverse wall",new(0,1.1f,-17.5f),new(14,2.2f,3),blue);
        Block("Traverse lip",new(0,2.14f,-15.99f),new(14,.12f,.02f),mint,false);
        Block("Traverse canopy",new(0,3.34f,-17.5f),new(3,.22f,3),orange);
        for(int meter=-6;meter<=6;meter++)
            Block("Meter "+meter,new(meter,1.76f,-15.985f),new(.07f,.4f,.025f),white,false);
        PrefabUtility.SaveAsPrefabAsset(rack,"Assets/Resources/GripCourse.prefab");
        Object.DestroyImmediate(rack);
        float start=3;
        for(int i=0;i<4;i++){
            float gap=1.5f+.75f*i;start+=gap;
            Box("Gap "+gap,new(-6,-.5f,start+3),new(4,1,6),slate);
            Box("Landing",new(-6,.001f,start+.12f),new(4,.005f,.24f),mint);
            start+=6;
        }
        Box("Hurdles",new(6,-.5f,20),new(4,1,34),slate);
        for(int i=1;i<=5;i++)Box("Block",new(6,.1f*i,6*i),new(3,.2f*i,.5f),orange);
        for(int i=0;i<22;i++){
            float h=5+(i*7%13);
            Box("Skyline",new((i%2==0?-1:1)*(15+i%4),h/2-5,i/2*6-8),new(5,h,5),i%3==0?white:slate);
        }
        foreach(int x in new[]{-1,1})Box("Gate",new(x*1.8f,2,37),new(.35f,4,.35f),orange);
        Box("Finish",new(0,4,37),new(3.95f,.35f,.35f),orange);
        var root=new GameObject("Courier");
        var m=root.AddComponent<OfflineCharacterMotor>();
        m.bodies=new Rigidbody[11];
        void Part(int id,string name,int parent,float x,float y,float w,float h,float d,float pivot,Material mat){
            var g=new GameObject(name);g.layer=30;g.transform.SetParent(root.transform);g.transform.position=new(x,y,0);
            var size=new Vector3(w,h,d);
            g.AddComponent<BoxCollider>().size=size;
            var visual=Box(id==2?"Helmet":"Shell",g.transform.position,size,mat);
            Object.DestroyImmediate(visual.GetComponent<Collider>());visual.transform.SetParent(g.transform);
            var b=m.bodies[id]=g.AddComponent<Rigidbody>();b.interpolation=RigidbodyInterpolation.Interpolate;
            b.mass=id<2?3:1;b.solverIterations=14;b.angularDamping=1;
            if(id==0){b.constraints=RigidbodyConstraints.FreezeRotation;return;}
            var j=g.AddComponent<ConfigurableJoint>();j.connectedBody=m.bodies[parent];
            j.anchor=new(0,pivot-y,0);j.connectedAnchor=j.connectedBody.transform.InverseTransformPoint(new Vector3(x,pivot,0));
            j.xMotion=j.yMotion=j.zMotion=ConfigurableJointMotion.Locked;j.rotationDriveMode=RotationDriveMode.Slerp;
            j.angularXMotion=j.angularYMotion=j.angularZMotion=ConfigurableJointMotion.Limited;
            j.lowAngularXLimit=new SoftJointLimit{limit=-75};j.highAngularXLimit=new SoftJointLimit{limit=75};
            j.angularYLimit=j.angularZLimit=new SoftJointLimit{limit=45};
        }
        Part(0,"Hip",0,0,1,.36f,.2f,.26f,0,blue);
        Part(1,"Chest",0,0,1.31f,.42f,.42f,.27f,1.1f,orange);
        Part(2,"Head",1,0,1.7f,.36f,.34f,.36f,1.52f,white);
        var visor=Box("Visor",new(0,1.72f,.18f),new(.32f,.13f,.04f),blue);
        Object.DestroyImmediate(visor.GetComponent<Collider>());visor.transform.SetParent(m.bodies[2].transform);
        for(int i=0;i<2;i++){
            int side=2*i-1;
            Part(3+i,"Arm"+i,1,side*.295f,1.31f,.145f,.32f,.16f,1.47f,orange);
            Part(5+i,"Thigh"+i,0,side*.105f,.7f,.17f,.4f,.19f,.9f,blue);
            Part(7+i,"Glove"+i,3+i,side*.295f,1,.14f,.3f,.15f,1.15f,mint);
            Part(9+i,"Boot"+i,5+i,side*.105f,.275f,.17f,.45f,.21f,.5f,white);
        }
        PrefabUtility.SaveAsPrefabAssetAndConnect(root,"Assets/Courier.prefab",InteractionMode.AutomatedAction);
        var view=cam.gameObject.AddComponent<OfflineCharacterTestBootstrap>();view.character=m;view.testCamera=cam;
        EditorSceneManager.SaveScene(scene,"Assets/Stride.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Stride.unity",true)};
        AssetDatabase.SaveAssets();
    }
    public static void Test(){
        EditorApplication.delayCall+=()=>{
            Make();
            SessionState.SetBool("stride",true);
            EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
        };
    }
    [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=state=>{
        if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("stride",false)){
            SessionState.SetBool("stride",false);new GameObject("Probe").AddComponent<StrideProbe>();
        }
    };}
}






