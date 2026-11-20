// Copy to Assets/Editor in the isolated validation project. Run SiegeTowerChecks.Render without -nographics.
using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SiegeTowerChecks
{
    public static void Render()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);RenderTexture texture=null;Texture2D image=null;
        try
        {
            int index=0;
            foreach(string name in new[]{"CannonTower","BallistaTower"})
            {
                var prefab=Resources.Load<GameObject>("Towers/"+name);if(prefab==null)throw new Exception("Missing "+name);
                var tower=UnityEngine.Object.Instantiate(prefab);SceneManager.MoveGameObjectToScene(tower,scene);tower.transform.position=new Vector3(index++*1.7f-.85f,0,0);
                var pivot=tower.transform.Find("Tower Parts/Weapon Pivot");var weapon=tower.GetComponent<TowerWeaponView>();
                weapon.Aim(pivot.position+Vector3.right*10);weapon.Step(1);
                if(Vector3.Dot(pivot.forward,Vector3.right)<.99f||Quaternion.Angle(tower.transform.rotation,Quaternion.identity)>.01f)throw new Exception("Independent weapon rotation failed: "+name);
                pivot.localRotation=Quaternion.identity;
            }
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(floor,scene);floor.transform.position=new Vector3(0,-.08f,0);floor.transform.localScale=new Vector3(4,.1f,2.1f);
            var floorMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));floorMaterial.color=new Color(.23f,.27f,.26f);floor.GetComponent<Renderer>().sharedMaterial=floorMaterial;
            var key=new GameObject("Key",typeof(Light));SceneManager.MoveGameObjectToScene(key,scene);key.transform.rotation=Quaternion.Euler(45,-35,0);key.GetComponent<Light>().type=LightType.Directional;key.GetComponent<Light>().intensity=2.2f;
            var fill=new GameObject("Fill",typeof(Light));SceneManager.MoveGameObjectToScene(fill,scene);fill.transform.rotation=Quaternion.Euler(35,145,0);fill.GetComponent<Light>().type=LightType.Directional;fill.GetComponent<Light>().intensity=.8f;
            var cameraObject=new GameObject("Preview Camera",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraObject,scene);var camera=cameraObject.GetComponent<Camera>();
            camera.transform.position=new Vector3(2.8f,2.4f,4.5f);camera.transform.LookAt(new Vector3(0,.65f,0));camera.orthographic=true;camera.orthographicSize=1.5f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.08f,.1f,.11f);camera.nearClipPlane=.05f;camera.farClipPlane=30;
            texture=new RenderTexture(1600,1000,24);texture.Create();camera.targetTexture=texture;camera.Render();
            var previous=RenderTexture.active;RenderTexture.active=texture;image=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);image.Apply();RenderTexture.active=previous;
            string output=Path.GetFullPath("../../artifacts/SiegeTowers.png");Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllBytes(output,image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(floorMaterial);Debug.Log("SIEGE_VISUAL_CHECK_OK independent-yaw,stationary-base,models: "+output);
        }
        finally{if(texture!=null){texture.Release();UnityEngine.Object.DestroyImmediate(texture);}if(image!=null)UnityEngine.Object.DestroyImmediate(image);EditorSceneManager.CloseScene(scene,true);}
    }
}
