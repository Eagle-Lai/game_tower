using System.IO;
using UnityEditor;
using UnityEngine;

namespace FTProject.EditorTools
{
    public static class BattleFinishBaker
    {
        public const string Path = "Assets/Art/Battle3D/Materials/Finish.png";

        // Periodic value noise. Each octave wraps on an integer lattice, including the warped fibres.
        static float Noise(float u, float v, int width, int height)
        {
            float x = Mathf.Repeat(u,1)*width, y = Mathf.Repeat(v,1)*height;
            int a = (int)x, b = (int)y;
            float Sample(int i,int j)
            {
                unchecked
                {
                    uint n = (uint)((i%width)*73856093 ^ (j%height)*19349663);
                    n ^= n >> 16;
                    n *= 0x7feb352du;
                    n ^= n >> 15;
                    return (n & 65535)/65535f - .5f;
                }
            }
            float t = Mathf.SmoothStep(0,1,x-a);
            return Mathf.Lerp(Mathf.Lerp(Sample(a,b),Sample(a+1,b),t),
                Mathf.Lerp(Sample(a,b+1),Sample(a+1,b+1),t),Mathf.SmoothStep(0,1,y-b));
        }

        [MenuItem("Tools/塔防/3D/烘焙共享材质细节")]
        public static void Bake()
        {
            const int size = 512;
            var map = new Texture2D(size,size,TextureFormat.RGB24,false,true);
            var pixels = new Color32[size*size];
            for(int i=0;i<pixels.Length;i++)
            {
                float u=(i%size+.5f)/size, v=(i/size+.5f)/size;
                float wash=Noise(u,v,8,8), fleck=Noise(u,v,173,173);
                float w=u+.063f*Noise(u,v,6,4)+.007f*Noise(u,v,31,9);
                float coat=.36f*wash+.55f*Noise(w,v,52,9)+.72f*Noise(w,v,194,22);
                float lacquer=.48f*wash+.45f*Noise(u,v,33,33)+.32f*fleck;
                float brass=.59f*Noise(u,v,12,164)+.45f*fleck+.32f*wash;
                pixels[i]=new Color(.5f+coat,.5f+lacquer,.5f+brass,1);
            }
            map.SetPixels32(pixels);
            File.WriteAllBytes(Path,map.EncodeToPNG());
            Object.DestroyImmediate(map);
            AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
            var ti=(TextureImporter)AssetImporter.GetAtPath(Path);
            ti.sRGBTexture=false;
            ti.mipmapEnabled=true;
            ti.wrapMode=TextureWrapMode.Repeat;
            ti.filterMode=FilterMode.Trilinear;
            ti.maxTextureSize=size;
            var mobile=ti.GetPlatformTextureSettings("Android");
            mobile.overridden=true;
            mobile.maxTextureSize=size;
            mobile.format=TextureImporterFormat.ETC2_RGB4;
            ti.SetPlatformTextureSettings(mobile);
            ti.SaveAndReimport();
            var material=BattleModelBuilder.Palette();
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            if (!texture || texture.mipmapCount < 2) throw new InvalidDataException(Path);
            material.SetTexture("_FinishMap",texture);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }
    }
}
