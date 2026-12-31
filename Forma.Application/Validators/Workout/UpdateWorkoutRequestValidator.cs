using Forma.Application.DTOs.Workout;

namespace Forma.Application.Validators.Workout;

// Replacing a workout follows exactly the same rules as creating one, except there is no client id.
public class UpdateWorkoutRequestValidator : WorkoutBodyRequestValidator<UpdateWorkoutRequest>
{
}