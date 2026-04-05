using UnityEngine;
using ThePale.Spawner;

namespace ThePale.Core
{
    /// <summary>
    /// Player-facing colony API: spend resources, place structures, reassign jobs.
    /// Wire UI or interaction systems to these methods; fires <see cref="EventBus"/> events on success.
    /// </summary>
    public class ColonyPlayerOrders : MonoBehaviour
    {
        [SerializeField] private ColonyResourceWallet wallet;
        [SerializeField] private VillageSpawner spawner;

        void Awake()
        {
            if (wallet == null)
                wallet = FindFirstObjectByType<ColonyResourceWallet>();
            if (spawner == null)
                spawner = FindFirstObjectByType<VillageSpawner>();
        }

        /// <summary>
        /// Order a new building at world position. Costs come from <see cref="BuildingDefinition"/> colony fields.
        /// </summary>
        public bool TryOrderBuild(BuildingDefinition definition, Vector3 worldPosition, out GameObject built)
        {
            built = null;
            if (definition == null || wallet == null || spawner == null)
            {
                Debug.LogWarning("[ColonyPlayerOrders] Missing wallet, spawner, or definition.");
                return false;
            }

            if (!wallet.CanAfford(definition.buildCostWood, definition.buildCostStone, definition.buildCostFood))
                return false;

            if (!wallet.TrySpend(definition.buildCostWood, definition.buildCostStone, definition.buildCostFood))
                return false;

            built = spawner.SpawnSingleBuildingAt(definition, worldPosition);
            if (built == null)
            {
                wallet.AddWood(definition.buildCostWood);
                wallet.AddStone(definition.buildCostStone);
                wallet.AddFood(definition.buildCostFood);
                return false;
            }

            EventBus.Publish(new ColonyStructurePlacedEvent
            {
                buildingRoot = built,
                definitionName = definition.buildingName,
                worldPosition = worldPosition
            });
            return true;
        }

        /// <summary>
        /// Reassign an NPC's workplace (next schedule cycle uses it; does not teleport).
        /// </summary>
        public bool TryAssignWorkplace(NPCIdentity npc, Location newWorkplace)
        {
            if (npc == null || newWorkplace == null)
                return false;
            return npc.AssignWorkplace(newWorkplace);
        }
    }
}
