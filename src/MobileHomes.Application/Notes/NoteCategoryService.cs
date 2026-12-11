using MobileHomes.Application.Common;
using MobileHomes.Domain.Notes;

namespace MobileHomes.Application.Notes;

public sealed class NoteCategoryService(INoteCategoryRepository categories, IQueryRunner runner, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<NoteCategoryDto>> ListAsync(bool includeHidden, CancellationToken ct)
    {
        var query = categories.Query();
        if (!includeHidden)
        {
            query = query.Where(c => c.IsActive);
        }

        var list = await runner.ToListAsync(query.OrderBy(c => c.Name), ct);
        return list.Select(ToDto).ToList();
    }

    /// <summary>Returns the category with this name (case-insensitive) or creates it.</summary>
    public async Task<NoteCategoryDto> CreateAsync(CreateCategoryInput input, CancellationToken ct)
    {
        var category = await FindOrAddAsync(categories, runner, input.Name, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToDto(category);
    }

    public async Task<NoteCategoryDto> UpdateAsync(Guid id, UpdateCategoryInput input, CancellationToken ct)
    {
        var category = await categories.GetAsync(id, ct)
            ?? throw new NotFoundException("category.not_found", "Category not found.");

        var normalized = NoteCategory.Normalize(input.Name ?? "");
        if (normalized != category.NormalizedName
            && await runner.AnyAsync(categories.Query().Where(c => c.NormalizedName == normalized && c.Id != id), ct))
        {
            throw new ConflictException("category.name_taken", "Another category already has this name.");
        }

        category.Rename(input.Name ?? "");
        if (input.IsActive)
        {
            category.Show();
        }
        else
        {
            category.Hide();
        }

        await unitOfWork.SaveChangesAsync(ct);
        return ToDto(category);
    }

    /// <summary>
    /// Finds a category by name (case-insensitive) or adds a new one to the repository
    /// (saved with the caller's unit of work). A hidden category with the name is shown again.
    /// </summary>
    internal static async Task<NoteCategory> FindOrAddAsync(
        INoteCategoryRepository categories, IQueryRunner runner, string? name, CancellationToken ct)
    {
        var candidate = new NoteCategory(name ?? ""); // validates the name
        var existingId = (await runner.ToListAsync(
            categories.Query().Where(c => c.NormalizedName == candidate.NormalizedName).Select(c => c.Id), ct))
            .Cast<Guid?>()
            .FirstOrDefault();

        if (existingId is { } id)
        {
            var existing = (await categories.GetAsync(id, ct))!;
            existing.Show();
            return existing;
        }

        categories.Add(candidate);
        return candidate;
    }

    internal static NoteCategoryDto ToDto(NoteCategory c) => new(c.Id, c.Name, c.IsActive);
}
