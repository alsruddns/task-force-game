using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.CompareBodies
{
    // Original cosmetic textile panels and canvas shoulder bag, independent of game rules.
    public static class BuildWardrobes34
    {
        static string Root="Assets/TaskForce/Art/TFART34";
        static Material Variant(Material origin,string name,Color tint)
        {
            string p=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(m==null){m=new Material(origin);AssetDatabase.CreateAsset(m,p);}else m.CopyPropertiesFromMaterial(origin);
            m.name=name;m.SetColor("_BaseColor",tint);EditorUtility.SetDirty(m);return m;
        }
        static Mesh Save(Mesh mesh,string name)
        {
            var path=Root+"/Meshes/"+name+".asset";mesh.name=name;var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old!=null){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        // Approved FBX source mesh coordinate is centimetre-scaled Blender X/Y/Z (renderer scale 100).
        // Preserve every original vertex, influence, bind matrix, UV, and normal; partition only jacket faces.
        sealed class TextileMesh
        {
            readonly Mesh source;readonly Vector3[] reference;readonly BoneWeight[] refWeights;readonly int[] jacketRef;
            readonly List<Vector3> points,normals;readonly List<Vector4> tangents;readonly List<Vector2> uv;readonly List<BoneWeight> weights;
            readonly List<List<int>> tris;
            public int OriginalCount=>source.vertexCount;
            public TextileMesh(Mesh src,Mesh near,int jacket)
            {
                source=src;reference=near.vertices;refWeights=near.boneWeights;jacketRef=near.GetTriangles(jacket);
                points=src.vertices.ToList();normals=src.normals.ToList();tangents=src.tangents.ToList();uv=src.uv.ToList();weights=src.boneWeights.ToList();
                tris=Enumerable.Range(0,src.subMeshCount).Select(i=>src.GetTriangles(i).ToList()).ToList();
            }
            public int Group(){tris.Add(new List<int>());return tris.Count-1;}
            // Exact planar textile cut, not a per-triangle centroid color substitution. Preserve original
            // vertex data; split only crossed faces and interpolate existing skin/UV attributes at seam.
            int SplitVertex(int a,int b,float t)
            {
                int index=points.Count;points.Add(Vector3.Lerp(points[a],points[b],t));normals.Add(Vector3.Lerp(normals[a],normals[b],t).normalized);
                var q=Vector4.Lerp(tangents[a],tangents[b],t);var d=new Vector3(q.x,q.y,q.z).normalized;tangents.Add(new Vector4(d.x,d.y,d.z,q.w<0?-1:1));uv.Add(Vector2.Lerp(uv[a],uv[b],t));
                var blend=new Dictionary<int,float>();
                void Push(BoneWeight w,float f){foreach(var pair in new[]{(w.boneIndex0,w.weight0),(w.boneIndex1,w.weight1),(w.boneIndex2,w.weight2),(w.boneIndex3,w.weight3)})if(pair.Item2>0){blend.TryGetValue(pair.Item1,out float n);blend[pair.Item1]=n+pair.Item2*f;}}
                Push(weights[a],1-t);Push(weights[b],t);var top=blend.OrderByDescending(x=>x.Value).Take(4).ToArray();float sum=top.Sum(x=>x.Value);var w=new BoneWeight();
                for(int i=0;i<top.Length;i++){int k=top[i].Key;float f=top[i].Value/sum;if(i==0){w.boneIndex0=k;w.weight0=f;}else if(i==1){w.boneIndex1=k;w.weight1=f;}else if(i==2){w.boneIndex2=k;w.weight2=f;}else{w.boneIndex3=k;w.weight3=f;}}
                weights.Add(w);return index;
            }
            void Cut(List<int> poly,Func<Vector3,float> signed,out List<int> positive,out List<int> negative)
            {
                positive=new List<int>();negative=new List<int>();if(poly.Count<3)return;
                for(int i=0;i<poly.Count;i++)
                {
                    int a=poly[i],b=poly[(i+1)%poly.Count];float da=signed(points[a]*100),db=signed(points[b]*100);bool pa=da>=0,pb=db>=0;
                    (pa?positive:negative).Add(a);
                    if(pa!=pb){int x=SplitVertex(a,b,Mathf.Clamp01(da/(da-db)));positive.Add(x);negative.Add(x);}
                }
            }
            void Fill(int slot,List<int> polygon)
            {
                for(int i=1;i+1<polygon.Count;i++)if(Vector3.Cross(points[polygon[i]]-points[polygon[0]],points[polygon[i+1]]-points[polygon[0]]).sqrMagnitude>1e-22f)tris[slot].AddRange(new[]{polygon[0],polygon[i],polygon[i+1]});
            }
            public void Divide(int jacket,int yoke,int sleeve,bool marcus)
            {
                var initial=tris[jacket].ToArray();tris[jacket].Clear();float y=marcus?1.345f:1.37f,x=marcus?.37f:.40f;
                for(int i=0;i<initial.Length;i+=3)
                {
                    var poly=new List<int>{initial[i],initial[i+1],initial[i+2]};Cut(poly,p=>p.z-y,out var upper,out var lower);Fill(yoke,upper);
                    Cut(lower,p=>p.x-x,out var right,out var mid);Fill(sleeve,right);
                    Cut(mid,p=>-p.x-x,out var left,out var center);Fill(sleeve,left);Fill(jacket,center);
                }
                if(tris[yoke].Count==0||tris[sleeve].Count==0)throw new Exception("empty cut panel");
            }
            public void Divide35(int jacket,int cut,int sleeve,int style)
            {
                float height=jacketRef.Max(i=>reference[i].z)*100f;float width=jacketRef.Max(i=>Mathf.Abs(reference[i].x))*100f;
                var initial=tris[jacket].ToArray();tris[jacket].Clear();
                for(int k=0;k<initial.Length;k+=3)
                {
                    var poly=new List<int>{initial[k],initial[k+1],initial[k+2]};
                    // Three genuinely different cloth tailoring boundaries, not a painted triangle-centroid mask.
                    Func<Vector3,float> seam=style==0?(p=>p.z-(height-.17f)+p.x*.20f):style==1?(p=>p.z-(height-.12f)-p.x*.25f):(p=>p.z-(height-.18f)+Mathf.Abs(p.x)*.30f);
                    float edge=width*(style==0?.77f:style==1?.59f:.71f);
                    Cut(poly,seam,out var top,out var rest);Fill(cut,top);
                    Cut(rest,p=>p.x-edge,out var r,out var mid);Fill(sleeve,r);
                    Cut(mid,p=>-p.x-edge,out var l,out var baseCloth);Fill(sleeve,l);Fill(jacket,baseCloth);
                }
                if(tris[cut].Count==0||tris[sleeve].Count==0)throw new Exception("empty class garment panel");
            }
            public float Front(float x,float z,bool rear=false)
            {
                float best=rear?float.NegativeInfinity:float.PositiveInfinity;
                for(int i=0;i<jacketRef.Length;i+=3)
                {
                    Vector3 a=reference[jacketRef[i]]*100,b=reference[jacketRef[i+1]]*100,c=reference[jacketRef[i+2]]*100;
                    float den=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);if(Mathf.Abs(den)<1e-7f)continue;
                    float u=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/den,v=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/den,w=1-u-v;
                    if(u<-.001f||v<-.001f||w<-.001f)continue;float y=u*a.y+v*b.y+w*c.y;best=rear?Mathf.Max(best,y):Mathf.Min(best,y);
                }
                if(!float.IsInfinity(best))return best;
                var n=jacketRef.OrderBy(i=>Mathf.Pow(reference[i].x*100-x,2)+Mathf.Pow(reference[i].z*100-z,2)).First();return reference[n].y*100;
            }
            int Vertex(Vector3 v,Vector3 n,Vector2 tex,Vector3 anchor)
            {
                // Pose deformation follows the closest original cloth vertex (no new bones).
                var q=anchor*.01f;float d=float.PositiveInfinity;int nearest=0;
                foreach(int j in jacketRef){float e=(reference[j]-q).sqrMagnitude;if(e<d){d=e;nearest=j;}}
                var w=refWeights[nearest];
                // Near and far use the same 53-index bind table: verify in caller.
                int i=points.Count;points.Add(v*.01f);normals.Add(n.normalized);tangents.Add(new Vector4(1,0,0,1));uv.Add(tex);weights.Add(w);return i;
            }
            void Quad(int slot,int a,int b,int c,int d){tris[slot].AddRange(new[]{a,b,c,a,c,d});}
            // A soft, rounded ordinary cloth satchel. Entirely non-functional decoration.
            public void Satchel(int shell,int flap,int ribbon,bool far)
            {
                float cx=.095f,cz=1.169f,rx=.098f,rz=.109f;
                float fy=Front(cx,cz)-.025f;
                int seg=far?8:16;var ring=new int[3,seg];
                for(int r=0;r<3;r++)for(int s=0;s<seg;s++)
                {
                    float t=(s+.5f)*Mathf.PI*2/seg;float dx=Mathf.Cos(t),dz=Mathf.Sin(t);
                    float sx=Mathf.Sign(dx)*Mathf.Pow(Mathf.Abs(dx),.65f),sz=Mathf.Sign(dz)*Mathf.Pow(Mathf.Abs(dz),.65f);
                    float k=r==1?1f:.83f;var p=new Vector3(cx+rx*sx*k,fy-(r==2?.067f:r==1?.048f:0),cz+rz*sz*k);
                    var n=new Vector3(dx*.75f,r==0?.75f:r==2?-.85f:0,dz*.75f);
                    ring[r,s]=Vertex(p,n,new Vector2(s/(float)seg,r*.47f),new Vector3(p.x,Front(p.x,p.z),p.z));
                }
                for(int r=0;r<2;r++)for(int s=0;s<seg;s++)Quad(shell,ring[r,s],ring[r,(s+1)%seg],ring[r+1,(s+1)%seg],ring[r+1,s]);
                int back=Vertex(new Vector3(cx,fy,cz),Vector3.up,new Vector2(.5f,.5f),new Vector3(cx,Front(cx,cz),cz));
                int front=Vertex(new Vector3(cx,fy-.071f,cz),-Vector3.up,new Vector2(.5f,.5f),new Vector3(cx,Front(cx,cz),cz));
                for(int s=0;s<seg;s++){tris[shell].AddRange(new[]{back,ring[0,(s+1)%seg],ring[0,s]});tris[shell].AddRange(new[]{front,ring[2,s],ring[2,(s+1)%seg]});}
                // Overlapping fabric flap, inset curved bottom edge with contrasting material.
                int cols=far?4:8;var f=new int[2,cols+1];
                for(int k=0;k<=cols;k++)
                {
                    float u=k/(float)cols,x=cx+Mathf.Lerp(-rx*.83f,rx*.83f,u);
                    for(int r=0;r<2;r++){float z=cz+(r==0?rz*.72f:rz*.04f+Mathf.Abs(u-.5f)*.038f);float y=fy-.076f+.010f*Mathf.Pow(Mathf.Abs(u-.5f)*2,2);f[r,k]=Vertex(new Vector3(x,y,z),-Vector3.up,new Vector2(u,r),new Vector3(x,Front(x,z),z));}
                }
                for(int k=0;k<cols;k++)Quad(flap,f[0,k],f[0,k+1],f[1,k+1],f[1,k]);
                // Broad decorative web of cloth draped along the approved garment front and back.
                // Surface sampled from existing jacket; no functional or equipment attachment engineering.
                int count=far?9:17;
                for(int side=0;side<2;side++)
                {
                    int[,] strip=new int[count,2];bool rear=side==1;
                    for(int k=0;k<count;k++)
                    {
                        float t=k/(float)(count-1),x=Mathf.Lerp(-.155f,cx,t),z=Mathf.Lerp(1.446f,rear?1.08f:cz+.055f,t);
                        for(int w=0;w<2;w++)
                        {
                            float xx=x+(w==0?-.016f:.016f),zz=z+(w==0?-.010f:.010f);float yy=Front(xx,zz,rear);
                            var anch=new Vector3(xx,yy,zz);strip[k,w]=Vertex(anch+new Vector3(0,rear?.013f:-.013f,0),rear?Vector3.up:-Vector3.up,new Vector2(w,t*4),anch);
                        }
                    }
                    for(int k=0;k<count-1;k++)Quad(ribbon,strip[k,0],strip[k,1],strip[k+1,1],strip[k+1,0]);
                }
            }
            // Original wind-wrap, shoulder drape and short asymmetric scarf; only decorative fabric.
            // All samples lie on the existing jacket and use the same native skin influences.
            public void Drape35(int slot,int style,bool far)
            {
                float h=jacketRef.Max(i=>reference[i].z)*100f,scale=h/1.4906f;
                int count=far?7:13,columns=far?4:8;
                for(int side=0;side<2;side++)
                {
                    bool rear=side==1;
                    if(style==2&&rear)continue;
                    var grid=new int[count,columns+1];
                    for(int row=0;row<count;row++)
                    {
                        float t=row/(float)(count-1);
                        // Victor: low folded cowl spanning both shoulders. Logan: single shoulder cloth.
                        // Raven: narrow, slanting scarf with tapered lower edge and softly rounded corners.
                        float center=style==0?0:style==1?Mathf.Lerp(-.11f,-.19f,t):Mathf.Lerp(-.015f,.055f,t);
                        float width=style==0?Mathf.Lerp(.118f,.158f,t):style==1?Mathf.Lerp(.071f,.060f,t):Mathf.Lerp(.077f,.043f,t);
                        float length=style==0?.16f:style==1?.145f:.235f;
                        for(int col=0;col<=columns;col++)
                        {
                            float u=(col/(float)columns)*2-1;
                            float x=(center+u*width)*scale;
                            float z=h-(.035f+t*length)*scale;
                            z+=((style==0?.045f:style==1?.017f:.052f)*Mathf.Abs(u)*t)*scale;
                            // Keep fabric follow offset restrained and add original shallow geometric folds.
                            float y=Front(x,z,rear);var anchor=new Vector3(x,y,z);
                            float fold=(.004f+.005f*Mathf.Sin(Mathf.PI*t)*Mathf.Cos(u*5))*scale;
                            var v=anchor+new Vector3(0,(rear?1:-1)*(.011f+fold),0);
                            grid[row,col]=Vertex(v,rear?Vector3.up:-Vector3.up,new Vector2(col/(float)columns,t),anchor);
                        }
                    }
                    for(int k=0;k<count-1;k++)for(int c=0;c<columns;c++)Quad(slot,grid[k,c],grid[k,c+1],grid[k+1,c+1],grid[k+1,c]);
                }
            }
            // Claire's original self-authored medical pouch is not Raven's class identity.
            // Remove only the pouch/mark/flap/seam topology in the copied wardrobe, leaving every vertex intact.
            public int RemoveMedicalPouch(Material[] materials,string group)
            {
                int removed=0;bool baseGroup=group=="Base_Combined";
                float cy=baseGroup?-.183f:group=="Light_Combined"?-.209f:-.222f;
                float cz=baseGroup?1.19f:1.17f;
                for(int slot=0;slot<materials.Length;slot++)
                {
                    string n=materials[slot].name;if(n!="Art25_Panel"&&n!="Art25_MedicalTeal"&&n!="Art25_MedicalIvory"&&n!="Art25_Stitch")continue;
                    var old=tris[slot].ToArray();tris[slot].Clear();
                    for(int k=0;k<old.Length;k+=3)
                    {
                        var v=(points[old[k]]+points[old[k+1]]+points[old[k+2]])*(100f/3f);
                        bool chest=Mathf.Abs(v.x)>.008f&&Mathf.Abs(v.x)<.151f&&Mathf.Abs(v.z-cz)<.085f;
                        // The original optional outer sleeves contain no non-pouch teal/ivory surfaces.
                        bool drop=(n=="Art25_MedicalTeal"||n=="Art25_MedicalIvory")?(baseGroup?chest:true):n=="Art25_Panel"&&baseGroup?v.z>1.04f:chest&&v.y<cy+.007f;
                        if(drop)removed++;else tris[slot].AddRange(new[]{old[k],old[k+1],old[k+2]});
                    }
                }
                return removed;
            }
            public Mesh Finish()
            {
                var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(points);m.SetNormals(normals);m.SetTangents(tangents);m.SetUVs(0,uv);m.boneWeights=weights.ToArray();m.bindposes=source.bindposes;m.subMeshCount=tris.Count;
                for(int i=0;i<tris.Count;i++)m.SetTriangles(tris[i],i);m.RecalculateBounds();return m;
            }
        }
        static void ApplyWardrobe(GameObject g,bool marcus,List<string> rows)
        {
            string who=marcus?"Marcus":"Owen";var lod=g.GetComponent<DistanceMeshPreview>();var basePart=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");var source=basePart.nearMesh;var far=basePart.farMesh;
            if(source.bindposes.Length!=53||far.bindposes.Length!=53||source.bindposes.Where((p,i)=>p!=far.bindposes[i]).Any())throw new Exception("Rig bind table changed");
            var baseMats=basePart.renderer.sharedMaterials;int jacket=Array.FindIndex(baseMats,m=>m.name=="Art22_JacketBaked");if(jacket<0)throw new Exception("Baked jacket missing");
            var jacketMat=baseMats[jacket];var yoke=Variant(jacketMat,who+"_Yoke",marcus?new Color(.52f,.56f,.52f):new Color(.67f,.73f,.65f));var sleeve=Variant(jacketMat,who+"_Sleeve",marcus?new Color(1.06f,1.07f,.96f):new Color(.79f,.78f,.64f));
            var outer=Variant(jacketMat,who+"_Jacket",marcus?new Color(.72f,.78f,.74f):new Color(.92f,.83f,.69f));
            var list=baseMats.ToList();list[jacket]=outer;list.Add(yoke);list.Add(sleeve);
            if(!marcus)
            {
                var panel=baseMats.Single(m=>m.name=="Art21_Panel");var binding=baseMats.Single(m=>m.name=="Art21_Binding");
                list.Add(Variant(panel,who+"_Canvas",new Color(1.16f,.99f,.74f)));list.Add(Variant(panel,who+"_Flap",new Color(1.40f,1.16f,.77f)));list.Add(Variant(binding,who+"_Strap",new Color(1.18f,1.12f,.86f)));
            }
            foreach(bool low in new[]{false,true})
            {
                var original=low?far:source;var mesh=new TextileMesh(original,source,jacket);int a=mesh.Group(),b=mesh.Group();mesh.Divide(jacket,a,b,marcus);
                if(!marcus){int c=mesh.Group(),d=mesh.Group(),e=mesh.Group();mesh.Satchel(c,d,e,low);}
                var result=mesh.Finish();if(result.subMeshCount!=list.Count||result.bindposes.Length!=53)throw new Exception("Garment mesh contract changed");
                var old=original.vertices;var now=result.vertices;for(int x=0;x<old.Length;x++)if(old[x]!=now[x])throw new Exception("Approved body points changed");
                var asset=Save(result,who+"_Base_"+(low?"Far":"Near"));if(low)basePart.farMesh=asset;else basePart.nearMesh=asset;
            }
            basePart.renderer.sharedMaterials=list.ToArray();basePart.renderer.sharedMesh=basePart.nearMesh;var envelope=basePart.renderer.localBounds;envelope.Encapsulate(basePart.nearMesh.bounds);basePart.renderer.localBounds=envelope;
            var p=lod.Parts.Where(x=>x.renderer.enabled).ToArray();rows.Add($"{who}: 53 bones; {p.Length} skinned renderers; near {p.Sum(x=>x.nearMesh.triangles.Length/3)}, far {p.Sum(x=>x.farMesh.triangles.Length/3)} triangles; {p.Sum(x=>x.nearMesh.subMeshCount)} submeshes, {p.SelectMany(x=>x.renderer.sharedMaterials).Distinct().Count()} materials; base source vertices preserved exactly; garment additions near {basePart.nearMesh.triangles.Length/3-source.triangles.Length/3}, far {basePart.farMesh.triangles.Length/3-far.triangles.Length/3} triangles");
        }
        static void ApplyWardrobe35(GameObject g,int style,List<string> rows)
        {
            string who=new[]{"Victor","Logan","Raven"}[style];bool female=style==2;
            var lod=g.GetComponent<DistanceMeshPreview>();var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");var source=part.nearMesh;var far=part.farMesh;
            if(source.bindposes.Length!=53||far.bindposes.Length!=53||source.bindposes.Where((p,i)=>p!=far.bindposes[i]).Any())throw new Exception("Approved bind table changed");
            var mats=part.renderer.sharedMaterials;string jacketName=female?"Art25_Jacket":"Art22_JacketBaked";int jacket=Array.FindIndex(mats,m=>m.name==jacketName);if(jacket<0)throw new Exception("original jacket missing: "+who);
            var origin=mats[jacket];var hues=new[]{new Color(.94f,.73f,.63f),new Color(.62f,.68f,.73f),new Color(.99f,.82f,.98f)};
            var yokes=new[]{new Color(.65f,.61f,.54f),new Color(.97f,1.00f,1.05f),new Color(.78f,.72f,.86f)};
            var cuffs=new[]{new Color(.80f,.77f,.66f),new Color(1.03f,.92f,.78f),new Color(.87f,.75f,1.02f)};
            var drapes=new[]{new Color(.88f,.67f,.52f),new Color(1.08f,1.15f,1.14f),new Color(.93f,.77f,1.02f)};
            var list=mats.ToList();list[jacket]=Variant(origin,who+"_Jacket",hues[style]);list.Add(Variant(origin,who+"_CutPanel",yokes[style]));list.Add(Variant(origin,who+"_Sleeve",cuffs[style]));
            // Overlay cloth uses the existing textile weave rather than jacket UV-dependent sculpt map.
            var textile=mats.First(m=>m.name==(female?"Art25_Panel":"Art21_Panel"));list.Add(Variant(textile,who+"_Drape",drapes[style]));
            for(int i=0;i<list.Count-3;i++)
            {
                var m=list[i];if(female&&m.name=="Art25_MedicalTeal")list[i]=Variant(m,who+"_NeutralBand",new Color(.87f,.72f,.94f));
                else if(female&&m.name=="Art25_MedicalIvory")list[i]=Variant(m,who+"_NeutralPiping",new Color(.63f,.61f,.70f));
                else if(m.name==(female?"Art25_Trousers":"Art21_Trousers"))list[i]=Variant(m,who+"_Trousers",female?new Color(.99f,.84f,1.11f):style==0?new Color(.92f,.78f,.68f):new Color(.66f,.78f,.96f));
            }
            foreach(bool low in new[]{false,true})
            {
                var original=low?far:source;var t=new TextileMesh(original,source,jacket);if(female){int removed=t.RemoveMedicalPouch(mats,"Base_Combined");if(removed<10)throw new Exception("missing original medical pouch");}int a=t.Group(),b=t.Group(),c=t.Group();t.Divide35(jacket,a,b,style);t.Drape35(c,style,low);
                var result=t.Finish();if(result.subMeshCount!=list.Count||result.bindposes.Length!=53||!original.vertices.SequenceEqual(result.vertices.Take(original.vertexCount)))throw new Exception("original body data changed");
                var asset=Save(result,who+"_Base_"+(low?"Far":"Near"));if(low)part.farMesh=asset;else part.nearMesh=asset;
            }
            part.renderer.sharedMesh=part.nearMesh;part.renderer.sharedMaterials=list.ToArray();var envelope=part.renderer.localBounds;envelope.Encapsulate(part.nearMesh.bounds);part.renderer.localBounds=envelope;
            if(female)
            {
                foreach(var shell in lod.Parts.Where(x=>x.renderer.name=="Light_Combined"||x.renderer.name=="Heavy_Combined"))
                {
                    var shellMaterials=shell.renderer.sharedMaterials;var originalNear=shell.nearMesh;
                    foreach(bool low in new[]{false,true})
                    {
                        var original=low?shell.farMesh:originalNear;var t=new TextileMesh(original,originalNear,0);int removed=t.RemoveMedicalPouch(shellMaterials,shell.renderer.name);if(removed<8)throw new Exception("missing shell medical pouch");
                        var result=t.Finish();if(!original.vertices.SequenceEqual(result.vertices))throw new Exception("female shell original vertices changed");var asset=Save(result,who+"_"+shell.renderer.name+"_"+(low?"Far":"Near"));if(low)shell.farMesh=asset;else shell.nearMesh=asset;
                    }
                    shell.renderer.sharedMesh=shell.nearMesh;
                }
            }
            // Preserve the exact existing hood shape with a subdued character-specific cloth hue.
            var hood=lod.Parts.Single(x=>x.renderer.name=="Face_Hood").renderer;var hm=hood.sharedMaterials;
            for(int i=0;i<hm.Length;i++)if(hm[i].name==(female?"Art26_HoodClaire":"Art26_HoodEthan"))hm[i]=Variant(hm[i],who+"_Hood",female?new Color(.96f,.87f,1.06f):style==0?new Color(1.15f,.89f,.75f):new Color(.81f,.92f,1.16f));hood.sharedMaterials=hm;
            var p=lod.Parts.Where(x=>x.renderer.enabled).ToArray();rows.Add($"{who}: exact original body/53 bones, {p.Length} skins, {p.Sum(x=>x.nearMesh.triangles.Length/3)} near / {p.Sum(x=>x.farMesh.triangles.Length/3)} far triangles, {p.Sum(x=>x.nearMesh.subMeshCount)} submeshes, {p.SelectMany(x=>x.renderer.sharedMaterials).Distinct().Count()} materials, added base triangles {part.nearMesh.triangles.Length/3-source.triangles.Length/3} / {part.farMesh.triangles.Length/3-far.triangles.Length/3}");
        }
        public static void BuildAndCapture35(){BuildLineup35();Capture17.CaptureLineup35();}
        public static void BuildLineup35()
        {
            Root="Assets/TaskForce/Art/TFART35";Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Meshes");AssetDatabase.Refresh();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART34/TFART34_Preview.unity",OpenSceneMode.Single);EditorSceneManager.SaveScene(scene,Root+"/TFART35_Preview.unity",true);scene=EditorSceneManager.OpenScene(Root+"/TFART35_Preview.unity",OpenSceneMode.Single);
            var names=new[]{"Ethan26","Claire26","Noah33","Alex33","Marcus34","Owen34"};var six=names.Select(GameObject.Find).ToArray();if(six.Any(x=>x==null))throw new Exception("Missing existing class");
            // Dedicated roster-only scene; earlier complete environment/creature preview remains untouched.
            foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))if(!six.Contains(a.gameObject))UnityEngine.Object.DestroyImmediate(a.gameObject);
            var rows=new List<string>();
            for(int i=0;i<3;i++)
            {
                var template=i==2?six[1]:six[0];var g=UnityEngine.Object.Instantiate(template,template.transform.parent);g.name=new[]{"Victor35","Logan35","Raven35"}[i];g.transform.SetPositionAndRotation(template.transform.position+Vector3.right*(i+1)*1.7f,template.transform.rotation);g.transform.localScale=template.transform.localScale;
                var eq=g.GetComponent<ArtEquipmentPreview>();var face=g.GetComponent<FaceAccessoryPreview>();string shell=i==1?"visual.armor.reinforced":null;eq.ApplyEquipment(shell,null);face.Apply(FaceAccessoryPreview.Style.Hood);g.GetComponent<VignetteActor>().Configure(eq,face,shell,null,FaceAccessoryPreview.Style.Hood,false);
                ApplyWardrobe35(g,i,rows);
            }
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();int actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;if(actors!=9||rs.Length!=44)throw new Exception("Dedicated roster scene count");rows.Add($"Static renderers {rs.Length}, triangles {rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3)}, roster actors {actors}");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines("../Docs/Art/TFART35/wardrobe_metrics.txt",rows);Debug.Log("TFART35_BUILD_PASS "+string.Join("\n",rows));
        }
        public static void BuildAndCapture(){Build();Capture17.CaptureWardrobes34();}
        public static void Build()
        {
            Root="Assets/TaskForce/Art/TFART34";
            Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Meshes");AssetDatabase.Refresh();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART33/TFART33_Preview.unity",OpenSceneMode.Single);EditorSceneManager.SaveScene(scene,Root+"/TFART34_Preview.unity",true);scene=EditorSceneManager.OpenScene(Root+"/TFART34_Preview.unity",OpenSceneMode.Single);
            var ethan=GameObject.Find("Ethan26");var old=GameObject.Find("Operator_05");if(ethan==null||old==null)throw new Exception("Missing approved base");var rows=new List<string>();
            for(int i=0;i<2;i++)
            {
                bool marcus=i==0;var g=UnityEngine.Object.Instantiate(ethan,old.transform.parent);g.name=marcus?"Marcus34":"Owen34";g.transform.SetPositionAndRotation(old.transform.position+Vector3.right*i*1.7f,old.transform.rotation);g.transform.localScale=ethan.transform.localScale;
                var eq=g.GetComponent<ArtEquipmentPreview>();var face=g.GetComponent<FaceAccessoryPreview>();string armor=marcus?"visual.armor.reinforced":null;eq.ApplyEquipment(armor,null);face.Apply(FaceAccessoryPreview.Style.Hood);g.GetComponent<VignetteActor>().Configure(eq,face,armor,null,FaceAccessoryPreview.Style.Hood,false);
                ApplyWardrobe(g,marcus,rows);
            }
            UnityEngine.Object.DestroyImmediate(old);var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();int actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            if(actors!=12||rs.Length!=44)throw new Exception("Preview changed unexpectedly");rows.Add($"Static renderers {rs.Length}, triangles {rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3)}, actors {actors} (one added to six-class comparison)");EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines("../Docs/Art/TFART34/wardrobe_metrics.txt",rows);Debug.Log("TFART34_BUILD_PASS "+string.Join("\n",rows));
        }
    }
}
