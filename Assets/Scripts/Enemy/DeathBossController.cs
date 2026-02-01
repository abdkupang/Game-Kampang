using Character;
using Combat.Enemy;
using DatabasesScripts;
using Enums;
using Pathfinding;
using Player;
using UIScripts;
using UnityEngine;

namespace Enemy
{
    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class DeathBossController : MonoBehaviour
    {
        private CharacterMovement characterMovement;
        private EnemyDatabaseConn DBConn;
        private CharacterStats characterStats;
        private bool isDead = false;

        private Transform target;
        private float nextWaypointDistance = 2f;
        private Path AIPath;
        private int currentWaypoint;
        private bool playerInRange = false;
        private Seeker seeker;

        private EnemyAttackController enemyAttackController;
        private bool canMove = true;
        private float nextAttack = 0f;
        private float summonCooldown = 4f;
        private float nextSummon = 0f;

        private bool playerDead = false;
        public AggroRange aggroRange;
        public HealthBar healthBar;

        public GameObject deathGhost;
        public Transform spawnPoint;

        // =========================
        // DEATH BOSS SFX
        // =========================
        [Header("Boss Death SFX")]
        [SerializeField] private AudioClip deathSFX;
        [SerializeField, Range(0f, 1f)] private float deathVolume = 1f;

        private AudioSource sfxSource;
        private Rigidbody2D rb;

        private void Awake()
        {
            characterMovement = GetComponent<CharacterMovement>();
            rb = GetComponent<Rigidbody2D>();

            characterMovement.SetRigidBody2D(rb);
            characterMovement.SetCharacterAnimationController(
                GetComponentInChildren<CharacterAnimationController>()
            );

            DBConn = new EnemyDatabaseConn(gameObject.name);
            characterStats = new CharacterStats(DBConn);

            summonCooldown = new AbilitiesDatabaseConn("Summon").GETAbilityCooldown();
            nextSummon = Time.time + 2f * summonCooldown;

            healthBar.SetMaxHealth(characterStats.GETHealth());
            isDead = false;

            enemyAttackController = GetComponentInChildren<EnemyAttackController>();
            enemyAttackController.SetAttackRange(characterStats.GETAttackRange());
            enemyAttackController.SetBasicAttackDamage(characterStats.GETAttackDamage());

            target = GameObject.Find("PlayerCharacter").transform;
            seeker = GetComponent<Seeker>();

            deathGhost.GetComponent<EnemyController>().aggroRange = aggroRange;

            // Audio
            sfxSource = GetComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;

            InvokeRepeating(nameof(UpdatePath), 0f, 0.5f);
        }

        private void UpdatePath()
        {
            if (playerInRange || playerDead || isDead) return;

            if (!aggroRange.IsPlayerInAggroRange())
            {
                AIPath = null;
                currentWaypoint = 0;
            }
            else if (seeker.IsDone())
            {
                seeker.StartPath(
                    characterMovement.GETCurrentPosition(),
                    target.position,
                    OnPathComplete
                );
            }
        }

        private void OnPathComplete(Path path)
        {
            if (!path.error)
            {
                AIPath = path;
                currentWaypoint = 0;
            }
        }

        private void FixedUpdate()
        {
            if (playerDead || isDead) return;

            Move();
            Attack();
        }

        private void Attack()
        {
            if (playerInRange && Time.time >= nextAttack)
            {
                if (transform.position.x > target.position.x)
                {
                    transform.localScale = new Vector3(-1, 1, 1);
                }

                enemyAttackController.BossAttack(
                    (DeathBossAttacks)Random.Range(0, 2)
                );

                nextAttack = Time.time + characterStats.GETAttackCooldown();
            }
            else if (
                Time.time >= nextSummon &&
                enemyAttackController.GetCurrentAnimation() == "Idle"
            )
            {
                enemyAttackController.BossAttack(DeathBossAttacks.Summon);
                nextSummon = Time.time + summonCooldown;
            }
        }

        public void Summon()
        {
            Instantiate(deathGhost, spawnPoint.position, spawnPoint.rotation)
                .name = "DeathGhost";
        }

        private void Move()
        {
            if (AIPath == null || playerInRange || !canMove ||
                target.GetComponent<PlayerController>().GETIsSwimming())
            {
                characterMovement.SetCharacterVelocity(Vector2.zero);
                return;
            }

            if (currentWaypoint >= AIPath.vectorPath.Count) return;

            float moveSpeed = characterStats.GETMoveSpeed();
            Vector2 direction =
                ((Vector2)AIPath.vectorPath[currentWaypoint]
                - characterMovement.GETCurrentPosition()).normalized;

            Vector2 force = direction * (moveSpeed * Time.deltaTime);

            if (Vector2.Distance(
                characterMovement.GETCurrentPosition(),
                AIPath.vectorPath[currentWaypoint]) < nextWaypointDistance)
            {
                currentWaypoint++;
            }

            characterMovement.SetCharacterVelocity(force);
        }

        // =========================
        // REQUIRED PUBLIC API
        // =========================

        public void SetReachedEndOfPath(bool check)
        {
            playerInRange = check;
        }

        public void FreezePosition()
        {
            canMove = false;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        public void UnfreezePosition()
        {
            canMove = true;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            ResetScale();
        }

        private void ResetScale()
        {
            if (transform.localScale.x < 0)
            {
                transform.localScale = Vector3.one;
            }
        }

        public void TakeDamage(float damage)
        {
            if (isDead) return;

            characterStats.TakeDamage(damage);
            healthBar.TakeDamage(damage);

            if (characterStats.GETHealth() < Mathf.Epsilon)
            {
                isDead = true;

                if (deathSFX != null)
                {
                    sfxSource.PlayOneShot(deathSFX, deathVolume);
                }

                GetComponentInChildren<CharacterAnimationController>()
                    .CharacterDeath();

                Invoke(nameof(Death), deathSFX != null ? deathSFX.length : 0f);
            }
        }

        public void Death()
        {
            Destroy(healthBar.gameObject);
            Destroy(gameObject);
        }

        public void PlayerIsDead()
        {
            playerDead = true;
            characterMovement.SetCharacterDirection(Direction.Idle);
        }
    }
}
