using UnityEngine;

namespace Rift.Yamato
{
    [SkipSerialisation]
    public sealed class RiftFx : MonoBehaviour
    {
        private SpriteRenderer art;
        private Color colour;
        private Vector2 from, to;
        private float lifetime, delay, start;
        private bool flying;

        private static RiftFx Make(Sprite image, Vector2 position, Vector2 span, float angle, Color tint, float life)
        {
            var obj = new GameObject("Yamato • FX");
            obj.transform.position = position;
            obj.transform.rotation = Quaternion.Euler(0,0,angle);
            Vector2 size = image.bounds.size;
            obj.transform.localScale = new Vector3(span.x/size.x,span.y/size.y,1);
            var fx = obj.AddComponent<RiftFx>();
            fx.art = obj.AddComponent<SpriteRenderer>();
            fx.art.sprite = image;
            fx.art.sortingLayerName = "Top";
            fx.art.sortingOrder = 25;
            fx.colour = fx.art.color = tint;
            fx.start = Time.time;
            fx.lifetime = life;
            return fx;
        }

        public static void Line(Vector2 a, Vector2 b, float width, float duration, bool gold)
        {
            Vector2 d = b-a;
            Make(Mod.Streak, (a+b)*.5f, new Vector2(d.magnitude,width),
                Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,
                gold ? new Color(1f,.88f,.54f) : new Color(.52f,.95f,1f),duration);
        }
        public static void Ring(Vector2 c, float r, float duration)
        {
            int steps = r>2 ? 40 : 24;
            for (int i=0;i<steps;i++)
            {
                float a=i*2*Mathf.PI/steps, b=(i+1)*2*Mathf.PI/steps;
                Line(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,
                     c+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r,
                     r>2 ? .112f : .07f,duration,i%(steps/4)==0);
            }
        }
        public static void Flash(Vector2 p, float size, float life)
        {
            Make(Mod.Aura,p,new Vector2(size,size),0,new Color(.20f,.75f,1f,.75f),life).art.sortingOrder = 22;
        }
        public static void Sword(Vector2 a,Vector2 b,float hold,float duration)
        {
            var d=b-a;
            var fx=Make(Mod.Ghost,a,new Vector2(1.34f,.23f),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,
                Color.white,hold+duration+.10f);
            fx.from=a; fx.to=b; fx.delay=hold; fx.flying=true;
        }
        private void Update()
        {
            float t=Time.time-start;
            if (t>=lifetime) { Destroy(gameObject); return; }
            if (flying)
            {
                float k=Mathf.Clamp01((t-delay)/(lifetime-delay-.10f));
                transform.position=Vector2.Lerp(from,to,k*k);
            }
            Color c=colour;
            c.a*=flying ? Mathf.Clamp01((lifetime-t)/.10f) : 1f-Mathf.SmoothStep(0f,1f,t/lifetime);
            art.color=c;
        }
    }
}
