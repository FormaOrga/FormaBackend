using Forma.Domain.Interfaces;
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
                    Id = Guid.Parse("e283a456-dd15-479d-a680-28edc98e168c"),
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
                    Id = Guid.Parse("5f90288a-a8e3-4e2f-a58c-068bd9c8ad07"),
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
                    Id = Guid.Parse("9afb0235-9b47-4592-bd75-ff6991bf0a6c"),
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
                    Id = Guid.Parse("422cb6da-561d-458e-bfcb-4f219bfc9aa9"),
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
                    Id = Guid.Parse("21b70c04-7b9c-4f7d-9313-f57cc4c879b7"),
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
                    Id = Guid.Parse("d18c6747-c97e-4bd4-ba20-6c2725a8673b"),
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
                    Id = Guid.Parse("588c2c38-6c60-4225-9623-ac6925607bfc"),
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
                    Id = Guid.Parse("f9c5e7b4-df3d-4eb0-846b-6d37d00acc2d"),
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
                    Id = Guid.Parse("a42765e6-82b3-4040-b4db-1b150102d264"),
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
                    Id = Guid.Parse("822aa8ca-46e8-4f30-8a4a-b65aceb34417"),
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
                    Id = Guid.Parse("d19060df-27f2-4524-acbd-408b96a70711"),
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
                    Id = Guid.Parse("98512f51-d6f9-482e-b61d-ea0c180e26e5"),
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

