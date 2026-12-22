using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public sealed class CarTests
    {
        static readonly CarShape[] Shapes=new CarShape[3];
        static CarShape Shape(int model)=>Shapes[model]??=CarDesigns.Build(model);
        static Bounds Extent(CarShape shape)
        {
            var box=new Bounds(shape[Coat.Paint].At[0],Vector3.zero);
            foreach(var part in shape.Parts)
                foreach(int i in part.Index) box.Encapsulate(part.At[i]);
            return box;
        }

        [Test] public void BodiesMatchTheirDimensions([NUnit.Framework.Range(0,2)] int model)
        {
            var c=GarageBook.Current.cars[model];
            var box=Extent(Shape(model));
            Assert.That(box.size.z,Is.EqualTo(c.length).Within(.09f),"length");
            Assert.That(box.max.y,Is.EqualTo(c.height).Within(.05f),"height");
            Assert.That(box.min.y,Is.GreaterThan(-.24f),"ground clearance");
            Assert.That(box.extents.x,Is.LessThan(c.track*.5f+.30f),"mirrors");
            Assert.That(CarDesigns.Lines(model).Axle*2,Is.EqualTo(c.axle).Within(.001f),"axles");
            Assert.That(CarDesigns.Lines(model).Track*2,Is.EqualTo(c.track).Within(.001f),"track");
        }

        [Test] public void SurfacesAreCompleteAndSymmetrical([NUnit.Framework.Range(0,2)] int model)
        {
            Vector3 centre=Vector3.zero;
            int count=0;
            foreach(var part in Shape(model).Parts)
            {
                Assert.That(part.Index.Count%3,Is.Zero);
                for(int i=0;i<part.At.Count;i++)
                {
                    var p=part.At[i];
                    Assert.IsFalse(float.IsNaN(p.x+p.y+p.z),"position");
                    Assert.That(part.Normal[i].magnitude,Is.EqualTo(1).Within(.02f),"normal");
                    centre+=p;count++;
                }
                for(int i=0;i<part.Index.Count;i+=3)
                {
                    int a=part.Index[i],b=part.Index[i+1],c=part.Index[i+2];
                    var face=Vector3.Cross(part.At[b]-part.At[a],part.At[c]-part.At[a]);
                    var lit=part.Normal[a]+part.Normal[b]+part.Normal[c];
                    Assert.That(Vector3.Dot(face,lit),Is.GreaterThanOrEqualTo(-1e-6f),"a face points inwards");
                }
            }
            Assert.That(centre.x/count,Is.EqualTo(0).Within(.001f));
        }

        [Test] public void EveryCarHasGlassLampsAndPlates([NUnit.Framework.Range(0,2)] int model)
        {
            foreach(var coat in new[]{Coat.Paint,Coat.Glass,Coat.Gloss,Coat.Matte,Coat.White,Coat.Red,Coat.Brake,Coat.Amber,Coat.Plate})
                Assert.That(Shape(model)[coat].Index.Count,Is.GreaterThan(0),coat.ToString());
            foreach(int i in Shape(model)[Coat.White].Index)
                Assert.That(Shape(model)[Coat.White].At[i].z,Is.GreaterThan(1.5f),"white lamps face forward");
            foreach(int i in Shape(model)[Coat.Red].Index)
                Assert.That(Shape(model)[Coat.Red].At[i].z,Is.LessThan(-1.5f),"red lamps face backward");
        }

        // The tyre must turn and bounce without touching the wing above it.
        [Test] public void WheelsFitTheirArches([NUnit.Framework.Range(0,2)] int model)
        {
            var c=GarageBook.Current.cars[model];
            float inner=c.track*.5f-CarDesigns.Inset-.115f;
            foreach(int i in Shape(model)[Coat.Paint].Index)
            {
                var p=Shape(model)[Coat.Paint].At[i];
                if(Mathf.Abs(p.x)<inner || p.y<-.10f) continue;
                float gap=new Vector2(Mathf.Abs(p.z)-c.axle*.5f,p.y-CarLines.WheelY).magnitude;
                Assert.That(gap,Is.GreaterThan(CarDesigns.Radius+.03f));
            }
            var tyre=CarWheel.Build(model)[Coat.Rubber];
            float outside=0;
            foreach(var p in tyre.At) outside=Mathf.Max(outside,new Vector2(p.y,p.z).magnitude);
            Assert.That(outside,Is.EqualTo(CarDesigns.Radius).Within(.001f));
            // A tread that faces the axle would be invisible.
            for(int i=0;i<tyre.At.Count;i++)
            {
                var p=tyre.At[i];
                if(new Vector2(p.y,p.z).magnitude<CarDesigns.Radius-.001f) continue;
                Assert.That(Vector3.Dot(tyre.Normal[i],new Vector3(0,p.y,p.z).normalized),Is.GreaterThan(-.1f));
            }
        }

        [Test] public void MeshesStayWithinBudget([NUnit.Framework.Range(0,2)] int model)
        {
            int total=0;
            foreach(bool paint in new[]{true,false})
            {
                var mesh=CarMeshes.Body(model,paint);
                Assert.IsNotNull(mesh);
                Assert.AreSame(mesh,CarMeshes.Body(model,paint),"cars of one model share a mesh");
                total+=mesh.vertexCount;
            }
            Assert.That(total,Is.LessThan(48000));
            Assert.That(CarMeshes.Wheel(model,true).vertexCount,Is.LessThan(5000));
            Assert.IsNotNull(CarMeshes.Aero(model,false),"aero kit");
        }
    }
}
