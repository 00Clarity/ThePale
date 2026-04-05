using UnityEngine;

namespace ThePale.Core
{
    /// <summary>
    /// Village-wide resource pool for player colony orders (GDD §3.6 prep).
    /// Hook production/economy systems to add resources; <see cref="ColonyPlayerOrders"/> spends them.
    /// </summary>
    public class ColonyResourceWallet : MonoBehaviour
    {
        [Header("Stockpile")]
        [SerializeField] private int wood;
        [SerializeField] private int stone;
        [SerializeField] private int food;

        public int Wood => wood;
        public int Stone => stone;
        public int Food => food;

        public void AddWood(int amount) => wood = Mathf.Max(0, wood + amount);
        public void AddStone(int amount) => stone = Mathf.Max(0, stone + amount);
        public void AddFood(int amount) => food = Mathf.Max(0, food + amount);

        /// <summary>
        /// Returns true if all costs are paid atomically.
        /// </summary>
        public bool TrySpend(int woodCost, int stoneCost, int foodCost)
        {
            if (wood < woodCost || stone < stoneCost || food < foodCost)
                return false;
            wood -= woodCost;
            stone -= stoneCost;
            food -= foodCost;
            return true;
        }

        public bool CanAfford(int woodCost, int stoneCost, int foodCost) =>
            wood >= woodCost && stone >= stoneCost && food >= foodCost;

#if UNITY_EDITOR
        [ContextMenu("Debug +50 each")]
        void EditorGrant()
        {
            AddWood(50);
            AddStone(50);
            AddFood(50);
        }
#endif
    }
}
