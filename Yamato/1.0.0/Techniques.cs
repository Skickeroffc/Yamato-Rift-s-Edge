using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rift.Yamato
{
    public sealed partial class BladeController
    {
        private readonly Collider2D[] contacts = new Collider2D[384];
        private Vector2 Tip { get { return transform.TransformPoint(new Vector3(.79f, .059f, 0)); } }

        private sealed class CastContext
        {
            public readonly HashSet<PersonBehaviour> Holders = new HashSet<PersonBehaviour>();
            public readonly HashSet<PhysicalBehaviour> Hands = new HashSet<PhysicalBehaviour>();
            public readonly HashSet<int> Hit = new HashSet<int>();
            public void Add(GripBehaviour grip)
            {
                if (!grip) return;
                var limb = grip.GetComponent<LimbBehaviour>();
                if (limb && limb.Person) Holders.Add(limb.Person);
                if (grip.PhysicalBehaviour) Hands.Add(grip.PhysicalBehaviour);
            }
        }

        private void Begin(int id, Vector2 target)
        {
            grips.RemoveAll(g => !g || g.CurrentlyHolding != physical);
            if (physical.beingHeldByGripper && grips.Count == 0)
                foreach (var g in Object.FindObjectsOfType<GripBehaviour>())
                    if (g.CurrentlyHolding == physical) grips.Add(g);
            var context = new CastContext();
            foreach (var g in grips) context.Add(g);
            RiftFx.Flash(Tip, .66f, .16f);
            switch (id)
            {
                case 0: StartCoroutine(Judgement(target, context)); break;
                case 1: StartCoroutine(Wave(target, context)); break;
                case 2: StartCoroutine(Mirages(target, context)); break;
                case 3: StartCoroutine(Finale(target, context)); break;
            }
        }

        private void Sound(AudioClip clip, float volume)
        {
            if (clip && physical && physical.MainAudioSource) physical.PlayClipOnce(clip, volume);
        }

        private static Vector2 Dir(float radians)
        { return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)); }

        private void Strike(Vector2 a, Vector2 b, float radius, float power, Vector2 force, CastContext ctx, bool slice)
        {
            Vector2 v = b - a;
            int n = v.sqrMagnitude < .000001f
                ? Physics2D.OverlapCircleNonAlloc(a, radius, contacts)
                : Physics2D.OverlapCapsuleNonAlloc((a+b)*.5f,
                    new Vector2(v.magnitude + 2f*radius, radius*2f), CapsuleDirection2D.Horizontal,
                    Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg, contacts);
            for (int i = 0; i < n; i++)
            {
                var col = contacts[i];
                contacts[i] = null;
                if (!col || col.isTrigger || !col.attachedRigidbody) continue;
                var body = col.attachedRigidbody;
                var item = body.GetComponent<PhysicalBehaviour>();
                if (!item || item == physical || item.isDisintegrated || item.GetComponent<BladeController>()) continue;
                var limb = item.GetComponent<LimbBehaviour>();
                if (ctx.Hands.Contains(item) || (limb && (limb.ImmuneToDamage || ctx.Holders.Contains(limb.Person)))) continue;
                bool protectedNow = false;
                foreach (var grip in grips)
                {
                    if (!grip || grip.CurrentlyHolding != physical) continue;
                    var hand = grip.GetComponent<LimbBehaviour>();
                    if (grip.PhysicalBehaviour == item || (limb && hand && limb.Person && limb.Person == hand.Person))
                    { protectedNow = true; break; }
                }
                if (protectedNow || !ctx.Hit.Add(item.GetInstanceID())) continue;
                Vector2 push = force.sqrMagnitude > .0001f ? force.normalized : (body.worldCenterOfMass - a).normalized;
                if (body.bodyType == RigidbodyType2D.Dynamic)
                    body.AddForce(push * Mathf.Min(12f, body.mass * (slice ? 3f : 1.65f)), ForceMode2D.Impulse);
                if (limb)
                {
                    limb.Damage(power);
                    if (slice && limb && !limb.IsDismembered) limb.Slice();
                }
                else
                {
                    var damage = item.GetComponent<Messages.IDamage>();
                    if (damage != null) damage.Damage(power);
                    if (slice && item)
                    {
                        var fragile = item.GetComponent<Messages.IBreak>();
                        if (fragile != null) fragile.Break(push * 12f);
                    }
                }
            }
        }

        private IEnumerator Judgement(Vector2 p, CastContext ctx)
        {
            float r = TechniqueState.Range[0];
            Sound(Mod.Cut,.66f);
            RiftFx.Ring(p, r, .32f);
            for (int i=0; i<7; i++)
            {
                Vector2 d = Dir(.46f + i*2.39f);
                Vector2 c = p + new Vector2(-d.y,d.x) * (.22f*Mathf.Sin(7*i));
                RiftFx.Line(c-d*r*1.14f, c+d*r*1.14f, .135f, .20f, i%3==0);
                if (i==2)
                {
                    RiftFx.Flash(p, r*2.4f, .21f);
                    Strike(p,p,r,105f,Vector2.zero,ctx,true);
                }
                yield return new WaitForSeconds(.033f);
            }
        }

        private IEnumerator Wave(Vector2 target, CastContext ctx)
        {
            Vector2 start = Tip;
            Vector2 axis = (target - start).normalized;
            if (axis.sqrMagnitude < .5f) axis = ((Vector2)transform.TransformVector(Vector3.right)).normalized;
            Vector2 normal = new Vector2(-axis.y,axis.x);
            Sound(Mod.Rush,.67f);
            float max = TechniqueState.Range[1], travelled = 0f;
            while (travelled < max)
            {
                float next = Mathf.Min(travelled + .46f, max);
                Vector2 c = start + axis*next;
                Strike(start+axis*travelled,c,.79f,83f,axis,ctx,true);
                for (int i=-3;i<3;i++)
                {
                    float y=i*.29f, end=(i+1)*.29f;
                    RiftFx.Line(c+normal*y-axis*y*y*.8f, c+normal*end-axis*end*end*.8f,.17f,.095f,false);
                }
                if (Mathf.FloorToInt(next*2f)%2==0) RiftFx.Flash(c,1.04f,.12f);
                travelled = next;
                yield return new WaitForFixedUpdate();
            }
        }

        private IEnumerator Mirages(Vector2 p, CastContext ctx)
        {
            Sound(Mod.Chime,.5f);
            var points = new Vector2[5];
            const float wait = .28f;
            for (int i=0;i<5;i++)
            {
                points[i] = p+Dir(1.5708f+1.256637f*i)*2.65f;
                RiftFx.Sword(points[i],p,wait + i*.085f,.145f);
            }
            float startTime = Time.time;
            for (int i=0;i<5;i++)
            {
                while (Time.time-startTime < wait+i*.085f+.145f) yield return null;
                if (i%2==0) Sound(Mod.Cut,.32f);
                RiftFx.Line(points[i],p,.08f,.18f,false);
                RiftFx.Flash(p,.94f,.18f);
                ctx.Hit.Clear();
                Strike(points[i],p,.165f,28f,p-points[i],ctx,false);
                if (i == 4)
                {
                    ctx.Hit.Clear();
                    RiftFx.Ring(p,TechniqueState.Range[2],.24f);
                    Strike(p,p,TechniqueState.Range[2],45f,Vector2.zero,ctx,false);
                }
            }
        }

        private IEnumerator Finale(Vector2 p, CastContext ctx)
        {
            float r = TechniqueState.Range[3];
            Sound(Mod.Chime,.75f);
            RiftFx.Ring(p,r,.86f);
            RiftFx.Ring(p,r*.91f,.65f);
            for (int i=0;i<16;i++)
            {
                Vector2 d=Dir(i*2.39996f);
                Vector2 offset = new Vector2(-d.y,d.x) * (r*.76f*Mathf.Sin(i*43.3f));
                float chord = Mathf.Sqrt(r*r-offset.sqrMagnitude);
                RiftFx.Line(p+offset-d*chord,p+offset+d*chord,.074f,.83f-i*.032f,i%4==0);
                yield return new WaitForSeconds(.026f);
            }
            yield return new WaitForSeconds(.12f);
            Sound(Mod.Rush,.72f);
            RiftFx.Flash(p,r*2.2f,.34f);
            for (int i=0;i<10;i++)
            {
                Vector2 d=Dir(i*.31416f+.15f);
                RiftFx.Line(p-d*r,p+d*r,.19f,.24f,i%4==0);
            }
            if (CameraShakeBehaviour.main) CameraShakeBehaviour.main.Shake(.18f,p);
            Strike(p,p,r,230f,Vector2.zero,ctx,true);
        }
    }
}
