using System;
using UnityEngine;

namespace FarmLife.Production
{
    [Serializable]
    public class MachineJob
    {
        [SerializeField] private string jobId;
        [SerializeField] private string recipeCode;
        [SerializeField] private string inputItemCode;
        [SerializeField] private int inputAmount;
        [SerializeField] private string outputItemCode;
        [SerializeField] private int outputAmount;
        [SerializeField] private int batchQuantity = 1;
        [SerializeField] private float totalSeconds;
        [SerializeField] private float elapsedSeconds;
        [SerializeField] private int totalMinutes;
        [SerializeField] private int elapsedMinutes;
        [SerializeField] private bool isCompleted;

        public string JobId => jobId;
        public string RecipeCode => recipeCode;
        public string InputItemCode => inputItemCode;
        public int InputAmount => inputAmount;
        public string OutputItemCode => outputItemCode;
        public int OutputAmount => outputAmount;
        public int BatchQuantity => batchQuantity;
        public float TotalSeconds => totalSeconds > 0f ? totalSeconds : totalMinutes;
        public float ElapsedSeconds => elapsedSeconds;
        public float RemainingSeconds => Mathf.Max(0f, TotalSeconds - ElapsedSeconds);
        public int TotalMinutes => totalMinutes;
        public int ElapsedMinutes => elapsedMinutes;
        public bool IsCompleted => isCompleted;
        public float ProgressNormalized => TotalSeconds > 0f ? Mathf.Clamp01(ElapsedSeconds / TotalSeconds) : 1f;

        public MachineJob() { }

        public MachineJob(RecipeData recipe, int qty = 1, float overrideRemainingSec = -1f)
        {
            jobId = Guid.NewGuid().ToString("N");
            batchQuantity = Mathf.Max(1, qty);
            recipeCode = recipe.RecipeCode;
            inputItemCode = recipe.InputItemCode;
            inputAmount = recipe.InputAmount * batchQuantity;
            outputItemCode = recipe.OutputItemCode;
            outputAmount = recipe.OutputAmount * batchQuantity;
            totalMinutes = recipe.DurationInGameMinutes * batchQuantity;
            totalSeconds = Mathf.Max(1f, recipe.DurationInGameMinutes * batchQuantity);
            elapsedSeconds = overrideRemainingSec >= 0f ? Mathf.Clamp(totalSeconds - overrideRemainingSec, 0f, totalSeconds) : 0f;
            elapsedMinutes = 0;
            isCompleted = elapsedSeconds >= totalSeconds;
        }

        public bool AdvanceSeconds(float deltaSeconds)
        {
            if (isCompleted) return false;
            elapsedSeconds += Mathf.Max(0f, deltaSeconds);
            elapsedMinutes = Mathf.FloorToInt(elapsedSeconds);
            if (elapsedSeconds >= TotalSeconds)
            {
                elapsedSeconds = TotalSeconds;
                elapsedMinutes = totalMinutes;
                isCompleted = true;
                return true;
            }
            return false;
        }

        public bool AdvanceMinutes(int minutes) => AdvanceSeconds(minutes);
    }
}
