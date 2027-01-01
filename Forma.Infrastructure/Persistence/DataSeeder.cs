using System.Text.Json;
using System.Text.Json.Serialization;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
using Forma.Domain.Interfaces;

namespace Forma.Infrastructure.Persistence
{
    public class DataSeeder
    {
        private const string ResourceName = "Forma.Infrastructure.Persistence.SeedData.exercises.json";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IExerciseRepository _exerciseRepository;

        public DataSeeder(IExerciseRepository exerciseRepository) => _exerciseRepository = exerciseRepository;

        public async Task SeedAsync()
        {
            var seeds = await LoadSeedsAsync();

            // Insert only what is missing, so an existing database also gets new exercises.
            var existingIds = await _exerciseRepository.GetExistingIdsAsync(seeds.Select(s => s.Id).ToList());
            var missing = seeds.Where(s => !existingIds.Contains(s.Id)).Select(ToExercise).ToList();

            if (missing.Count == 0)
                return;

            await _exerciseRepository.AddRangeAsync(missing);
            await _exerciseRepository.SaveChangesAsync();
        }

        private static async Task<List<ExerciseSeed>> LoadSeedsAsync()
        {
            await using var stream = typeof(DataSeeder).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"Seed file '{ResourceName}' was not found.");

            return await JsonSerializer.DeserializeAsync<List<ExerciseSeed>>(stream, JsonOptions)
                ?? throw new InvalidOperationException("The exercise seed file is empty.");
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

        private sealed record ExerciseSeed(Guid Id, string Name, string Equipment, string Difficulty, List<MuscleSeed> Muscles);

        private sealed record MuscleSeed(Muscle Muscle, double Percentage);
    }
}