using FluentValidation;
using TuneBox.DTOs;

namespace TuneBox.Validators
{
    public class PlaylistValidator : AbstractValidator<PlaylistCreateUpdateDto>
    {
        public PlaylistValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Playlist name is required.")
                .MaximumLength(100).WithMessage("Playlist name cannot exceed 100 characters.");

            RuleFor(x => x.Description)
                .MaximumLength(300).WithMessage("Playlist description cannot exceed 300 characters.");
        }
    }

    public class GeneratePlaylistValidator : AbstractValidator<GeneratePlaylistDto>
    {
        public GeneratePlaylistValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Playlist name is required.")
                .MaximumLength(100).WithMessage("Playlist name cannot exceed 100 characters.");

            RuleFor(x => x.Genre)
                .NotEmpty().WithMessage("Genre is required.")
                .Must(g => !int.TryParse(g, out _)).WithMessage("The genre must be text, not a number.")
                .MaximumLength(50).WithMessage("The genre must not exceed 50 characters.");

            RuleFor(x => x.MaxDurationSeconds)
                .GreaterThan(0).WithMessage("Maximum duration must be greater than 0.");
        }
    }
}