using Synaptrace.Combat;
using UnityEngine;

namespace Synaptrace.Player
{
    /// <summary>Continuous joint animation with weapon-space hand targets; no pose-sheet swapping.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class OperatorRig : MonoBehaviour
    {
        private PlayerController player;
        private OperatorLoadout loadout;
        private PlayerWeaponController weapon;
        private PlayerVitality health;
        private Transform pose, mount;
        private SpriteRenderer torso, chest, head, visor, crown, belt, pack, shoulder, insignia, abilityGlow;
        private SpriteRenderer[] upperLeg=new SpriteRenderer[2],lowerLeg=new SpriteRenderer[2],feet=new SpriteRenderer[2],knees=new SpriteRenderer[2];
        private SpriteRenderer[] upperArm=new SpriteRenderer[2],lowerArm=new SpriteRenderer[2],hands=new SpriteRenderer[2];
        private float stride,runBlend,airBlend,lean,bob,landing;
        private bool wasGrounded;
        private readonly Color dark=new Color(.065f,.09f,.13f);
        public static GameObject Create(PlayerController player)
        {
            var go=new GameObject(PlayerVisualFactory.VisualRootName); go.transform.SetParent(player.transform,false);
            var rig=go.AddComponent<OperatorRig>(); rig.player=player; rig.loadout=player.GetComponent<OperatorLoadout>(); rig.health=player.GetComponent<PlayerVitality>(); rig.Build();
            return go;
        }
        private SpriteRenderer Part(string name,Sprite shape,Vector2 size,Color color,int order)
        {
            var go=new GameObject(name); go.transform.SetParent(pose,false);
            var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=shape; sr.color=color; sr.sortingOrder=order;
            go.transform.localScale=new Vector3(size.x,size.y,1); return sr;
        }
        private void Build()
        {
            pose=new GameObject("Jointed operator").transform; pose.SetParent(transform,false);
            mount=new GameObject(PlayerVisualFactory.WeaponMountName).transform; mount.SetParent(transform,false);
            abilityGlow=Part("Ability field",OperatorShapes.Disc,new Vector2(1.1f,1.5f),Color.clear,18);
            for(int i=0;i<2;i++)
            {
                int order=19+i*4;
                upperLeg[i]=Part("Thigh "+i,OperatorShapes.Hex,new Vector2(.18f,.31f),dark,order);
                lowerLeg[i]=Part("Shin "+i,OperatorShapes.Hex,new Vector2(.15f,.30f),Color.gray,order);
                feet[i]=Part("Boot "+i,OperatorShapes.Hex,new Vector2(.25f,.12f),dark,order+1);
                knees[i]=Part("Knee plate "+i,OperatorShapes.Hex,new Vector2(.16f,.14f),Color.gray,order+1);
                upperArm[i]=Part("Upper arm "+i,OperatorShapes.Hex,new Vector2(.15f,.24f),dark,20+i*7);
                lowerArm[i]=Part("Forearm "+i,OperatorShapes.Hex,new Vector2(.14f,.24f),Color.gray,20+i*7);
                hands[i]=Part("Glove "+i,OperatorShapes.Disc,new Vector2(.13f,.13f),dark,21+i*7);
            }
            pack=Part("Power pack",OperatorShapes.Hex,new Vector2(.17f,.35f),dark,19);
            torso=Part("Armored torso",OperatorShapes.Hex,new Vector2(.42f,.43f),dark,23);
            chest=Part("Chest shell",OperatorShapes.Hex,new Vector2(.34f,.30f),Color.gray,24);
            belt=Part("Utility belt",OperatorShapes.Hex,new Vector2(.36f,.11f),dark,25);
            head=Part(PlayerVisualFactory.SpriteObjectName,OperatorShapes.Hex,new Vector2(.33f,.31f),Color.gray,26);
            crown=Part("Helmet top",OperatorShapes.Hex,new Vector2(.28f,.10f),Color.gray,27);
            visor=Part("Luminous visor",OperatorShapes.Hex,new Vector2(.24f,.087f),Color.cyan,28);
            shoulder=Part("Shoulder plate",OperatorShapes.Hex,new Vector2(.23f,.21f),Color.gray,28);
            insignia=Part("Class insignia",OperatorShapes.Hex,new Vector2(.08f,.12f),Color.cyan,25);
        }
        private void LateUpdate()
        {
            if(player==null) return;
            if(weapon==null) weapon=player.GetComponent<PlayerWeaponController>();
            float dt=Time.deltaTime, smooth=1-Mathf.Exp(-16*dt);
            var spec=loadout.Spec; float facing=player.FacingDirection;
            float speed=Mathf.Abs(player.CurrentVelocity.x);
            runBlend=Mathf.Lerp(runBlend,player.IsGrounded ? Mathf.Clamp01(speed/6) : 0,smooth);
            airBlend=Mathf.Lerp(airBlend,player.IsGrounded ? 0 : 1,smooth);
            stride+=dt*(speed*.42f+1f)*Mathf.PI;
            if(player.IsGrounded && !wasGrounded) landing=.055f;
            wasGrounded=player.IsGrounded; landing=Mathf.MoveTowards(landing,0,dt*.35f);
            float phase=player.IsPhasing ? 1 : 0;
            lean=Mathf.Lerp(lean,-player.CurrentVelocity.x*facing*.65f-phase*22,smooth);
            bob=Mathf.Lerp(bob,Mathf.Abs(Mathf.Sin(stride))*runBlend*.035f+Mathf.Sin(Time.time*2.5f)*.012f-landing,smooth);
            pose.localScale=new Vector3(facing,1,1);
            Vector2 hip=new Vector2(phase*.1f,-.035f+bob);
            Vector2 upper=hip+new Vector2(-lean*.004f,.25f-phase*.08f);
            Color accent=spec.Color;
            abilityGlow.color=new Color(accent.r,accent.g,accent.b,loadout.AbilityActive ? .13f+Mathf.Sin(Time.time*10)*.04f : 0);
            Set(abilityGlow,Vector2.up*.06f,new Vector2(1.15f,1.55f),0);
            Color shell=Color.Lerp(new Color(.28f,.36f,.46f),accent,.36f);
            if(health!=null && Time.time-health.LastHitAt<.16f) shell=Color.white;
            torso.color=dark; chest.color=shell; head.color=Color.Lerp(shell,Color.white,.16f); crown.color=accent; visor.color=Color.Lerp(accent,Color.white,.55f);
            shoulder.color=shell; insignia.color=accent;
            Set(torso,upper,new Vector2(spec.Role==OperatorRole.Vanguard ? .48f : .38f,.43f),lean);
            Set(chest,upper+new Vector2(.025f,.015f),new Vector2(spec.Role==OperatorRole.Vanguard ? .37f : .29f,.29f),lean);
            Set(pack,upper+new Vector2(-.22f,.02f),new Vector2(spec.Role==OperatorRole.Engineer ? .24f : .14f,.33f),lean);
            Set(belt,hip+Vector2.up*.06f,new Vector2(.36f,.11f),lean*.3f);
            Vector2 headPoint=upper+new Vector2(-lean*.003f,.34f);
            Set(head,headPoint,new Vector2(.34f,.30f),lean*.25f);
            Set(crown,headPoint+new Vector2(-.025f,.1f),new Vector2(spec.Role==OperatorRole.Strider ? .35f : .27f,.07f),lean*.25f);
            Set(visor,headPoint+new Vector2(.065f,.01f),new Vector2(.23f,.082f),lean*.25f);
            Set(insignia,upper+new Vector2(.10f,-.025f),new Vector2(.055f,.09f),lean);
            for(int i=0;i<2;i++)
            {
                float a=stride+i*Mathf.PI;
                Vector2 foot=new Vector2(Mathf.Sin(a)*.26f*runBlend+(i==0 ? -.085f : .085f),-.535f+Mathf.Max(0,Mathf.Cos(a))*.17f*runBlend);
                foot=Vector2.Lerp(foot,new Vector2(i==0 ? -.20f : .15f,i==0 ? -.36f : -.25f),airBlend);
                if(phase>0) foot=new Vector2(i==0 ? -.40f : -.15f,i==0 ? -.47f : -.30f);
                Vector2 knee=Bend(hip,foot,.265f,.265f,1);
                Segment(upperLeg[i],hip,knee,.18f); Segment(lowerLeg[i],knee,foot,.145f);
                Set(knees[i],knee,new Vector2(.155f,.13f),0); Set(feet[i],foot+new Vector2(.045f,0),new Vector2(.235f,.12f),Mathf.Sin(a)*runBlend*10);
                lowerLeg[i].color=Color.Lerp(shell,dark,i==0 ? .45f : .08f); knees[i].color=Color.Lerp(accent,shell,.6f);
            }
            Vector2 shoulderPoint=upper+new Vector2(-.06f,.10f);
            mount.localPosition=new Vector3(facing*(upper.x+.13f),upper.y+.01f,0);
            // Weapon visuals settle after the mount, then both arms follow the exact grips.
            weapon?.UpdateVisualPose();
            for(int i=0;i<2;i++)
            {
                Vector2 hand=weapon!=null && weapon.IsArmed ? (Vector2)pose.InverseTransformPoint(i==0 ? weapon.SupportHand : weapon.TriggerHand) : shoulderPoint+new Vector2(i==0 ? -.1f : .15f,-.30f);
                Vector2 elbow=Bend(shoulderPoint,hand,.24f,.26f,-1);
                Segment(upperArm[i],shoulderPoint,elbow,.14f); Segment(lowerArm[i],elbow,hand,.13f); Set(hands[i],hand,new Vector2(.115f,.115f),0);
                lowerArm[i].color=Color.Lerp(shell,dark,i==0 ? .35f : 0);
            }
            Set(shoulder,shoulderPoint,new Vector2(spec.Role==OperatorRole.Vanguard ? .28f : .20f,.18f),lean);
        }
        private static Vector2 Bend(Vector2 start,Vector2 end,float a,float b,float side)
        {
            Vector2 delta=end-start; float d=Mathf.Clamp(delta.magnitude,.001f,a+b-.001f);
            Vector2 dir=delta.sqrMagnitude>.00001f ? delta.normalized : Vector2.down;
            float along=(a*a-b*b+d*d)/(2*d);
            return start+dir*along+new Vector2(-dir.y,dir.x)*Mathf.Sqrt(Mathf.Max(0,a*a-along*along))*side;
        }
        private static void Segment(SpriteRenderer part,Vector2 a,Vector2 b,float width)
        { Set(part,(a+b)*.5f,new Vector2(width,Vector2.Distance(a,b)+.06f),Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg-90); }
        private static void Set(SpriteRenderer part,Vector2 position,Vector2 size,float angle)
        { part.transform.localPosition=position; part.transform.localScale=new Vector3(size.x,size.y,1); part.transform.localRotation=Quaternion.Euler(0,0,angle); }
    }

    public static class OperatorShapes
    {
        private static Sprite hex,disc;
        public static Sprite Hex => hex!=null ? hex : hex=Create(false);
        public static Sprite Disc => disc!=null ? disc : disc=Create(true);
        private static Sprite Create(bool round)
        {
            const int n=96; var texture=new Texture2D(n,n,TextureFormat.RGBA32,false) { filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,name="Original operator vector primitive" };
            var pixels=new Color[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                float px=Mathf.Abs((x+.5f)/n*2-1),py=Mathf.Abs((y+.5f)/n*2-1);
                float edge=round ? 1-Mathf.Sqrt(px*px+py*py) : Mathf.Min(1-Mathf.Max(px,py),(1.72f-px-py)*.707f);
                float shade=.72f+.28f*(y/(float)n);
                if(edge<.055f) shade*=.68f;
                pixels[y*n+x]=new Color(shade,shade,shade,Mathf.Clamp01(edge*n*.5f));
            }
            texture.SetPixels(pixels);texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),n,0,SpriteMeshType.FullRect);
        }
    }
}
