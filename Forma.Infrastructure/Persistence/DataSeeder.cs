using Forma.Application.Interfaces;
using Forma.Domain.Entities;
using Forma.Domain.Enums;

namespace Forma.Infrastructure.Persistence
{
    public class DataSeeder
    {
        private readonly IExerciseRepository _exerciseRepository;

        public DataSeeder(IExerciseRepository exerciseRepository) => _exerciseRepository = exerciseRepository;

        public async Task SeedAsync()
        {
            if (await _exerciseRepository.AnyAsync())
                return; // already seeded, skip

            var exercises = new List<Exercise>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Barbell Bench Press",
                    Equipment = "Barbell",
                    Difficulty = "Intermediate",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 60 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 15 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 15 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.LateralHeadTriceps, PercentageContribution = 10 }
                    }
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Dumbbell Bench Press",
                    Equipment = "Dumbbell",
                    Difficulty = "Intermediate",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 55 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 20 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 15 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.LateralHeadTriceps, PercentageContribution = 10 }
                    }
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Barbell Incline Bench Press",
                    Equipment = "Barbell",
                    Difficulty = "Intermediate",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 50 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 25 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 15 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.LateralHeadTriceps, PercentageContribution = 10 }
                    }
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Incline Dumbbell Press",
                    Equipment = "Dumbbell",
                    Difficulty = "Intermediate",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 45 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 30 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 15 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.LateralHeadTriceps, PercentageContribution = 10 }
                    }
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Decline Barbell Bench Press",
                    Equipment = "Barbell",
                    Difficulty = "Intermediate",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 70 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 5 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 10 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.LateralHeadTriceps, PercentageContribution = 15 }
                    }
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Cable Chest Fly",
                    Equipment = "Cable",
                    Difficulty = "Beginner",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 55 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 35 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 10 }
                    }
                },

                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Machine Chest Fly",
                    Equipment = "Machine",
                    Difficulty = "Beginner",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 60 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 30 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 10 }
                    }
                },

                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Dumbbell Chest Fly",
                    Equipment = "Dumbbell",
                    Difficulty = "Intermediate",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 55 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 35 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 10 }
                    }
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Low To High Cable Fly",
                    Equipment = "Cable",
                    Difficulty = "Intermediate",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 65 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 25 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 10 }
                    }
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "High To Low Cable Fly",
                    Equipment = "Cable",
                    Difficulty = "Intermediate",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 70 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 20 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 10 }
                    }
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Chest Dips",
                    Equipment = "Bodyweight",
                    Difficulty = "Advanced",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 55 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.LateralHeadTriceps, PercentageContribution = 20 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 15 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 10 }
                    }
                },

                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Assisted Chest Dips",
                    Equipment = "Machine",
                    Difficulty = "Beginner",
                    MuscleInvolvements = new List<ExerciseMuscleInvolvement>
                    {
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.SternocostalHead, PercentageContribution = 55 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.LateralHeadTriceps, PercentageContribution = 20 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.AnteriorDelts, PercentageContribution = 15 },
                        new() { Id = Guid.NewGuid(), Muscle = Muscle.ClavicularHead, PercentageContribution = 10 }
                    }
                },
            };

            await _exerciseRepository.AddRangeAsync(exercises);
            await _exerciseRepository.SaveChangesAsync();
        }
    }
}

