using UnityEngine;

namespace Eldoria
{
    public sealed class WorldInteractable : MonoBehaviour
    {
        public enum InteractionKind { Guide, Pickup, Sign, Door, Shop, Garage, HorseStable, BusStop, BusVehicle, Vehicle, Pray }
        public InteractionKind kind;
        public string title;
        public string description;
        public string itemId;
        public string itemName;
        public int amount = 1;
        public string locationId;
        public int stopIndex;

        public void Activate(GameBootstrap game)
        {
            if (game == null) return;
            if (kind == InteractionKind.Guide) game.OpenGuideDialog();
            else if (kind == InteractionKind.Sign) game.OpenDialog(title, description, false);
            else if (kind == InteractionKind.Door)
            {
                DoorToggle door = GetComponent<DoorToggle>();
                if (door != null) { door.Toggle(); game.ShowNotice(door.isOpen ? "Door opened." : "Door closed."); }
            }
            else if (kind == InteractionKind.Shop) game.OpenShop(locationId);
            else if (kind == InteractionKind.Garage) game.OpenGarage();
            else if (kind == InteractionKind.HorseStable) game.OpenHorseRental();
            else if (kind == InteractionKind.BusStop) game.InteractWithBusStop(stopIndex);
            else if (kind == InteractionKind.BusVehicle)
            {
                BusRouteVehicle bus = GetComponentInParent<BusRouteVehicle>();
                if (bus != null) game.OpenBusBoarding(bus);
            }
            else if (kind == InteractionKind.Vehicle)
            {
                RideableVehicle vehicle = GetComponent<RideableVehicle>();
                if (vehicle != null) vehicle.Enter();
            }
            else if (kind == InteractionKind.Pray) game.PrayAtShrine(this);
            else if (kind == InteractionKind.Pickup)
            {
                if (itemId == "herb") game.CollectHerb(this, amount);
                else game.CollectPickup(this, itemId, itemName, amount);
            }
        }
    }

    public sealed class EnemyAI : MonoBehaviour
    {
        public GameBootstrap game;
        public string enemyName = "Mossback raider";
        public int maxHealth = 60;
        public float walkSpeed = 2.3f;
        public int rewardXP = 35;
        public int rewardCoins = 6;

        private int health;
        private float attackTimer;
        private float roamTimer;
        private Vector3 roamTarget;
        private Renderer bodyRenderer;
        private Vector3 initialPosition;

        public void Initialize(GameBootstrap owner, string label, Color color, int hp)
        {
            game = owner;
            enemyName = label;
            maxHealth = hp;
            health = maxHealth;
            initialPosition = transform.position;
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Raider";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.78f, 0.95f, 0.78f);
            Collider bodyCollider = body.GetComponent<Collider>();
            if (bodyCollider != null) Destroy(bodyCollider);
            bodyRenderer = body.GetComponent<Renderer>();
            bodyRenderer.sharedMaterial = RuntimeMaterial.Create(color, 0.05f);
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Raider hood";
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 2.0f, 0.02f);
            head.transform.localScale = new Vector3(0.62f, 0.64f, 0.62f);
            head.GetComponent<Renderer>().sharedMaterial = RuntimeMaterial.Create(new Color(0.22f, 0.18f, 0.15f), 0.05f);
            Destroy(head.GetComponent<Collider>());
            CapsuleCollider collider = gameObject.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 1f, 0f);
            collider.height = 2.15f;
            collider.radius = 0.52f;
            collider.isTrigger = true;
        }

        private void Update()
        {
            if (game == null || game.Player == null || !game.IsInWorld) return;
            float distance = Vector3.Distance(transform.position, game.Player.transform.position);
            if (distance < 17f && distance > 1.9f)
            {
                Vector3 target = game.Player.transform.position;
                target.y = transform.position.y;
                transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
                Vector3 face = target - transform.position;
                if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), Time.deltaTime * 5f);
            }
            else if (distance >= 17f)
            {
                roamTimer -= Time.deltaTime;
                if (roamTimer <= 0f || Vector3.Distance(transform.position, roamTarget) < 1f)
                {
                    roamTimer = Random.Range(2f, 5f);
                    Vector2 offset = Random.insideUnitCircle * 7f;
                    roamTarget = initialPosition + new Vector3(offset.x, 0f, offset.y);
                }
                Vector3 target = roamTarget;
                target.y = transform.position.y;
                transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * 0.38f * Time.deltaTime);
            }

            attackTimer -= Time.deltaTime;
            if (distance < 2.15f && attackTimer <= 0f && game.CanControl)
            {
                attackTimer = 1.65f;
                game.Player.TakeDamage(Random.Range(7f, 12f));
            }
        }

        public void TakeHit(int damage)
        {
            if (health <= 0) return;
            health -= damage;
            if (health <= 0)
            {
                if (game != null)
                {
                    game.AddExperience(rewardXP);
                    game.Save.SetCoinBalance(game.Save.coins + rewardCoins);
                    game.ShowNotice(enemyName + " defeated  •  +" + rewardXP + " XP  •  +" + rewardCoins + " coins");
                }
                Destroy(gameObject);
            }
        }
    }
}
