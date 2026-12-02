using UnityEngine;

namespace FarmLife.Production
{
    [CreateAssetMenu(fileName = "Recipe_New", menuName = "FarmLife/Production/Recipe Data")]
    public class RecipeData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string recipeCode;
        [SerializeField] private string displayName;
        [TextArea(2, 3)]
        [SerializeField] private string description;

        [Header("Ingredients & Output")]
        [SerializeField] private string inputItemCode;
        [SerializeField] private int inputAmount = 2;
        [SerializeField] private string outputItemCode;
        [SerializeField] private int outputAmount = 1;

        [Header("Processing")]
        [SerializeField] private int durationInGameMinutes = 60;
        [SerializeField] private int requiredLevel = 1;

        public string RecipeCode => string.IsNullOrEmpty(recipeCode) ? name.ToLower() : recipeCode;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? RecipeCode : displayName;
        public string Description => description;
        public string InputItemCode => inputItemCode;
        public int InputAmount => Mathf.Max(1, inputAmount);
        public string OutputItemCode => outputItemCode;
        public int OutputAmount => Mathf.Max(1, outputAmount);
        public int DurationInGameMinutes => Mathf.Max(1, durationInGameMinutes);
        public int RequiredLevel => requiredLevel;

        public static RecipeData CreateRuntime(string code, string name, string inCode, int inQty, string outCode, int outQty, int minutes = 60)
        {
            var r = CreateInstance<RecipeData>();
            r.name = code;
            r.recipeCode = code;
            r.displayName = name;
            r.inputItemCode = inCode;
            r.inputAmount = inQty;
            r.outputItemCode = outCode;
            r.outputAmount = outQty;
            r.durationInGameMinutes = minutes;
            return r;
        }
    }
}
