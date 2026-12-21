using System;
using UnityEngine;

namespace MythicChronicles
{
    public enum HeroAnimation { Entrance, Idle, Run, Attack, Skill, Ultimate, Hit, Death, Victory }

    /// <summary>
    /// Production art integration contract.
    /// Prefabs can be placed at Resources/Chronicles/Heroes/{id}/{skin}.prefab
    /// or Resources/Chronicles/Heroes/{id}.prefab (default fallback).
    /// Animator triggers should be: Entrance, Idle, Run, Attack, Skill, Ultimate, Hit, Death, Victory.
    /// Optional VFX live at Resources/Chronicles/VFX/Entrances/{id}.
    /// </summary>
    public sealed class HeroVisualDriver : MonoBehaviour
    {
        private Transform hand, pivot;
        private float castTime;
        private bool casting;
        private string identity;
        public Transform CastOrigin { get { return hand; } }

        private void BindCast(string id, Material armor)
        {
            identity = id;
            if (!IsPlaceholder)
            {
                foreach (var child in GetComponentsInChildren<Transform>(true))
                    if (child.name == "CastOrigin") { hand=child; return; }
                if (animator != null && animator.isHuman && animator.avatar != null && animator.avatar.isValid)
                    hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (hand == null)
                    foreach (var child in GetComponentsInChildren<Transform>(true))
                        if (child.name=="RightHand" || child.name=="mixamorig:RightHand" || child.name=="hand_r")
                        { hand=child; break; }
                return;
            }
            if (id!="ra" && id!="zeus" && id!="anubis" && id!="poseidon" && id!="isis") return;
            pivot = new GameObject("Cast shoulder").transform;
            pivot.SetParent(transform,false);
            pivot.localPosition=new Vector3(.32f,.36f,0);
            Part(pivot,PrimitiveType.Capsule,new Vector3(0,0,.34f),new Vector3(.2f,.38f,.2f),armor).localRotation=Quaternion.Euler(90,0,0);
            hand=Part(pivot,PrimitiveType.Sphere,new Vector3(0,0,.75f),Vector3.one*.23f,armor);
            if (id=="poseidon" || id=="anubis" || id=="ra")
            {
                Part(pivot,PrimitiveType.Cylinder,new Vector3(0,.08f,.75f),new Vector3(.06f,.86f,.06f),armor);
                if(id=="poseidon")
                {
                    Part(pivot,PrimitiveType.Cube,new Vector3(0,.72f,.75f),new Vector3(.51f,.06f,.06f),armor);
                    for(int j=-1;j<=1;j++)
                        Part(pivot,PrimitiveType.Cylinder,new Vector3(.23f*j,.90f,.75f),new Vector3(.052f,.21f,.052f),armor);
                }
                else Part(pivot,PrimitiveType.Sphere,new Vector3(0,.95f,.75f),new Vector3(.29f,.29f,.1f),armor);
                hand=new GameObject("CastOrigin").transform;
                hand.SetParent(pivot,false);
                hand.localPosition=new Vector3(0,id=="poseidon"?1.11f:.95f,.75f);
            }
            pivot.localRotation=Quaternion.Euler(32,0,0);
        }

        private Transform Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
        {
            var piece=GameObject.CreatePrimitive(shape);
            var col=piece.GetComponent<Collider>();
            if(col!=null) { col.enabled=false; Destroy(col); }
            piece.transform.SetParent(parent,false);
            piece.transform.localPosition=position;
            piece.transform.localScale=scale;
            if(material!=null) piece.GetComponent<Renderer>().sharedMaterial=material;
            return piece.transform;
        }

        public void AdvanceCast(float dt)
        {
            if (!casting || pivot==null) return;
            float t=Mathf.Clamp01(castTime);
            float pitch=32f-76f*Mathf.Sin(Mathf.PI*Mathf.Pow(t,.57f));
            float yaw=(identity=="poseidon"?36f:16f)*Mathf.Sin(2f*Mathf.PI*t);
            pivot.localRotation=Quaternion.Euler(pitch,yaw,0);
            castTime+=dt;
            if(t>=1f) casting=false;
        }

        private Animator animator;
        private HeroAnimation currentLoop;
        private bool loopInitialized;
        public bool IsPlaceholder { get; private set; }

        public static HeroVisualDriver Spawn(HeroDefinition hero, string skin, Transform parent,
            Material fallbackMaterial)
        {
            if (hero == null) throw new ArgumentNullException("hero");
            string safeSkin = string.IsNullOrEmpty(skin) ? "default" : skin.Trim();
            // Identifiers are from the static catalog: never accept a path separator from untrusted data.
            if (safeSkin.Contains("/") || safeSkin.Contains("\\") || safeSkin.Contains(".."))
                safeSkin = "default";

            string basePath = "Chronicles/Heroes/" + hero.id;
            GameObject prefab = Resources.Load<GameObject>(basePath + "/" + safeSkin);
            if (prefab == null) prefab = Resources.Load<GameObject>(basePath);
            GameObject view;
            bool placeholder = prefab == null;
            if (placeholder)
            {
                view = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                view.name = hero.name + " - ART PLACEHOLDER";
                Renderer renderer = view.GetComponent<Renderer>();
                if (renderer != null && fallbackMaterial != null) renderer.sharedMaterial = fallbackMaterial;
                Collider collider = view.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
            }
            else
            {
                view = Instantiate(prefab);
                view.name = hero.name + " - " + safeSkin;
            }
            view.transform.SetParent(parent, false);
            HeroVisualDriver driver = view.GetComponent<HeroVisualDriver>();
            if (driver == null) driver = view.AddComponent<HeroVisualDriver>();
            driver.IsPlaceholder = placeholder;
            driver.animator = view.GetComponentInChildren<Animator>(true);
            driver.currentLoop = HeroAnimation.Idle;
            driver.loopInitialized = false;
            driver.BindCast(hero.id, fallbackMaterial);
            return driver;
        }

        public void EntranceFX(string id)
        {
            GameObject prefab = Resources.Load<GameObject>("Chronicles/VFX/Entrances/" + id);
            if (prefab == null) return;
            GameObject effect = Instantiate(prefab, transform, false);
            effect.transform.localPosition = Vector3.zero;
            Destroy(effect, 7f);
        }

        public void Play(HeroAnimation animation)
        {
            if (animation == HeroAnimation.Skill || animation == HeroAnimation.Ultimate)
            {
                casting=true;
                castTime=0;
            }
            if (animator == null) return;
            bool looping = animation == HeroAnimation.Idle || animation == HeroAnimation.Run;
            if (looping && loopInitialized && currentLoop == animation) return;
            if (looping) { currentLoop = animation; loopInitialized = true; }

            string key = animation.ToString();
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == key && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.SetTrigger(key);
                    return;
                }
            }
            // If a supplied animation controller has no matching trigger, no exception is raised.
        }
    }
}
