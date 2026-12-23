using System;
using System.Collections;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;

namespace RecycleItem;

/// <summary>The thief mini-boss, wearing Grindle's sprites in verdigris. For now it lives, gets hit and dies, but does not attack.</summary>
internal class Pilferer : MonoBehaviour
{
    HealthManager health;
    tk2dSpriteAnimator animator;
    Rigidbody2D body;
    Coroutine routine;

    internal static IEnumerator Spawn(Vector2 position)
    {
        yield return GameAssets.Load();
        if (!GameAssets.Grindle) yield break;

        // Inactive while it is built: the game's components read these fields in Awake.
        var go = new GameObject("Pilferer") { layer = (int)PhysLayers.ENEMIES };
        go.SetActive(false);
        go.transform.position = new Vector3(position.x, position.y, 0.006f);

        go.AddComponent<MeshFilter>();
        // On this renderer only, so Grindle keeps his colours. SpriteFlash adds to this block, it does not replace it.
        var look = new MaterialPropertyBlock();
        look.SetTexture("_MainTex", GameAssets.PilfererAtlas);
        go.AddComponent<MeshRenderer>().SetPropertyBlock(look);
        var firstFrame = GameAssets.Grindle.GetClipByName("Idle").frames[0];
        go.AddComponent<tk2dSprite>().SetSprite(firstFrame.spriteCollection, firstFrame.spriteId);
        go.AddComponent<tk2dSpriteAnimator>().Library = GameAssets.Grindle;

        // Physics and recoil values are those of the game's own small thief enemy.
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 1.5f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var box = go.AddComponent<BoxCollider2D>();
        box.offset = new Vector2(0f, -0.6f);
        box.size = new Vector2(1.1f, 1.75f);

        var recoil = go.AddComponent<Recoil>();
        SetField(recoil, "recoilSpeedBase", 15f);
        SetField(recoil, "recoilDuration", 0.15f);

        var flash = go.AddComponent<SpriteFlash>();
        SetField(flash, "children");
        SetField(flash, "parents");
        SetField(go.AddComponent<EnemyHitEffectsRegular>(), "profile", GameAssets.HitProfile);

        var hm = go.AddComponent<HealthManager>();
        hm.hp = Plugin.PilfererHp.Value;
        SetField(hm, "damageScaling");
        SetField(hm, "itemDropGroups");
        SetField(hm, "slashImpactPrefab", GameAssets.SlashImpact);

        go.AddComponent<Pilferer>();
        go.SetActive(true);
        Plugin.Log.LogInfo($"Pilferer spawned at {position} in {go.scene.name}, hp={hm.hp}");
    }

    /// <summary>Sets a private serialized field. Without a value, creates the default object the Unity editor would have saved.</summary>
    static void SetField(object target, string name, object value = null)
    {
        var field = AccessTools.Field(target.GetType(), name);
        field.SetValue(target, value ?? Activator.CreateInstance(field.FieldType, true));
    }

    void Start()
    {
        health = GetComponent<HealthManager>();
        animator = GetComponent<tk2dSpriteAnimator>();
        body = GetComponent<Rigidbody2D>();
        health.TookDamage += () => Run(Flinch());
        health.OnDeath += () => Run(Die());
        Run(Live());
    }

    void Run(IEnumerator next)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(next);
    }

    IEnumerator Live()
    {
        while (true)
        {
            FaceHero();
            animator.Play("Idle");
            yield return new WaitForSeconds(UnityEngine.Random.Range(1.5f, 3f));
            yield return PlayOnce("Rummage Start");
            animator.Play("Rummage");
            yield return new WaitForSeconds(UnityEngine.Random.Range(1.5f, 3f));
            yield return PlayOnce("Rummage End");
        }
    }

    IEnumerator Flinch()
    {
        FaceHero();
        yield return PlayOnce("Startle");
        yield return new WaitForSeconds(0.3f);
        yield return Live();
    }

    IEnumerator Die()
    {
        gameObject.layer = (int)PhysLayers.CORPSE;
        health.GetPhysicalPusher()?.SetActive(false);
        float away = Mathf.Sign(transform.position.x - Plugin.Hero.position.x);
        body.linearVelocity = new Vector2(6f * away, 10f);
        StolenTools.Drop(transform.position);
        yield return PlayOnce("Slapped");
        yield return new WaitForSeconds(1.5f);
        Destroy(gameObject);
    }

    IEnumerator PlayOnce(string clip)
    {
        animator.Play(clip);
        yield return new WaitForSeconds(animator.CurrentClip.frames.Length / animator.CurrentClip.fps);
    }

    // The sprites face left.
    void FaceHero()
    {
        var hero = Plugin.Hero;
        if (hero) transform.localScale = new Vector3(hero.position.x > transform.position.x ? -1f : 1f, 1f, 1f);
    }
}

/// <summary>The stolen tools the pilferer drops: touch them to bring them back to the Architect.</summary>
internal class StolenTools : MonoBehaviour
{
    Vector3 start;
    float readyAt;

    internal static void Drop(Vector3 position)
    {
        if (Quest.Step != QuestStep.GrindleMet) return;
        // Same layer as the game's item pickups.
        var go = new GameObject("Stolen Tools") { layer = (int)PhysLayers.PARTICLE };
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.6f;
        // shortcut: uses the chisel's icon, replace it when the tool set has its own art.
        go.AddComponent<SpriteRenderer>().sprite = Plugin.Tool.Item.GetInventorySprite(ToolItem.IconVariants.Default);
        go.AddComponent<BoxCollider2D>();
        var rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.linearVelocity = new Vector2(0f, 12f);
        go.AddComponent<StolenTools>();
    }

    void Start()
    {
        start = transform.position;
        readyAt = Time.time + 0.7f;
    }

    void Update()
    {
        // Lava or a hole must not swallow the quest item.
        if (transform.position.y < start.y - 8f)
        {
            GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            transform.position = start;
        }
        var hero = Plugin.Hero;
        if (Time.time < readyAt || !hero || Vector2.Distance(hero.position, transform.position) > 1.5f) return;
        if (Quest.Advance(QuestStep.GrindleMet)) Quest.ShowMessage("Stolen_Tools");
        Destroy(gameObject);
    }
}
