using System.Text.Json;
using System.Text.Json.Serialization;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
using Forma.Domain.Interfaces;

namespace Forma.Infrastructure.Persistence
{
    public class DataSeeder
    {
        private const string ExercisesResourceName = "Forma.Infrastructure.Persistence.SeedData.exercises.json";
        private const string FoodsResourceName = "Forma.Infrastructure.Persistence.SeedData.foods.json";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IExerciseRepository _exerciseRepository;
        private readonly IFoodItemRepository _foodItemRepository;

        public DataSeeder(IExerciseRepository exerciseRepository, IFoodItemRepository foodItemRepository)
        {
            _exerciseRepository = exerciseRepository;
            _foodItemRepository = foodItemRepository;
        }

        public async Task SeedAsync()
        {
            await SeedExercisesAsync();
            await SeedFoodItemsAsync();
        }

        private async Task SeedExercisesAsync()
        {
            var seeds = await LoadSeedsAsync<ExerciseSeed>(ExercisesResourceName, "exercise");

            // Insert only what is missing, so an existing database also gets new exercises.
            var existingIds = await _exerciseRepository.GetExistingIdsAsync(seeds.Select(s => s.Id).ToList());
            var missing = seeds.Where(s => !existingIds.Contains(s.Id)).Select(ToExercise).ToList();

            if (missing.Count == 0)
                return;

            await _exerciseRepository.AddRangeAsync(missing);
            await _exerciseRepository.SaveChangesAsync();
        }

        private async Task SeedFoodItemsAsync()
        {
            var seeds = await LoadSeedsAsync<FoodSeed>(FoodsResourceName, "food");

            // Fixed GUIDs make re-running the seeder idempotent, while newly added foods are still inserted.
            var existingIds = await _foodItemRepository.GetExistingIdsAsync(seeds.Select(s => s.Id).ToList());
            var missing = seeds.Where(s => !existingIds.Contains(s.Id)).Select(ToFoodItem).ToList();

            if (missing.Count == 0)
                return;

            await _foodItemRepository.AddRangeAsync(missing);
            await _foodItemRepository.SaveChangesAsync();
        }

        private static async Task<List<T>> LoadSeedsAsync<T>(string resourceName, string label)
        {
            await using var stream = typeof(DataSeeder).Assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Seed file '{resourceName}' was not found.");

            return await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions)
                ?? throw new InvalidOperationException($"The {label} seed file is empty.");
        }

        private static Exercise ToExercise(ExerciseSeed seed) => new()
        {
            Id = seed.Id,
            Name = seed.Name,
            Equipment = seed.Equipment,
            Difficulty = seed.Difficulty,
            MuscleInvolvements = seed.Muscles
                .Select(m => new ExerciseMuscleInvolvement
                {
                    Id = Guid.NewGuid(),
                    Muscle = m.Muscle,
                    PercentageContribution = m.Percentage
                })
                .ToList()
        };

        private static FoodItem ToFoodItem(FoodSeed seed) => new()
        {
            Id = seed.Id,
            Name = seed.Name,
            Calories = seed.Calories,
            Protein = seed.Protein,
            Carbohydrates = seed.Carbohydrates,
            Fats = seed.Fats,
            Fiber = seed.Fiber,
            Sugar = seed.Sugar,
            Sodium = seed.Sodium,
            Cholesterol = seed.Cholesterol,
            Potassium = seed.Potassium,
            Calcium = seed.Calcium,
            Iron = seed.Iron,
            Magnesium = seed.Magnesium,
            Zinc = seed.Zinc,
            VitaminA = seed.VitaminA,
            VitaminB6 = seed.VitaminB6,
            VitaminB12 = seed.VitaminB12,
            VitaminC = seed.VitaminC,
            VitaminD = seed.VitaminD,
            VitaminE = seed.VitaminE,
            VitaminK = seed.VitaminK
        };

        private sealed record ExerciseSeed(Guid Id, string Name, string Equipment, string Difficulty, List<MuscleSeed> Muscles);

        private sealed record MuscleSeed(Muscle Muscle, double Percentage);

        private sealed record FoodSeed(
            Guid Id,
            string Name,
            double Calories,
            double Protein,
            double Carbohydrates,
            double Fats,
            double Fiber,
            double Sugar,
            double Sodium,
            double Cholesterol,
            double Potassium,
            double Calcium,
            double Iron,
            double Magnesium,
            double Zinc,
            double VitaminA,
            double VitaminB6,
            double VitaminB12,
            double VitaminC,
            double VitaminD,
            double VitaminE,
            double VitaminK);
    }
}
