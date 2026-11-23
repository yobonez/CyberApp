using CyberApp.ApplicationService.Exceptions;
using CyberApp.ApplicationService.Helpers;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Domain.Entities;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.ApplicationService.Services;

public sealed class CategoryService(ICategoryRepository repository, IUnitOfWork unitOfWork) : ICategoryService
{
    public async Task<List<CategoryDto>> GetAllAsync() =>
        (await repository.GetAllOrderedAsync()).Select(ToDto).ToList();

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request)
    {
        var name = request.Name.Trim();
        var slug = await UniqueSlugAsync(name, null);

        var category = new Category { Name = name, Slug = slug };
        await repository.AddAsync(category);
        await unitOfWork.SaveChangesAsync();
        return ToDto(category);
    }

    public async Task<CategoryDto> RenameAsync(int id, CreateCategoryRequest request)
    {
        var category = await repository.GetByIdAsync(id) ?? throw new NotFoundException("Category not found.");
        category.Name = request.Name.Trim();
        category.Slug = await UniqueSlugAsync(category.Name, id);

        repository.Update(category);
        await unitOfWork.SaveChangesAsync();
        return ToDto(category);
    }

    public async Task DeleteAsync(int id)
    {
        var category = await repository.GetByIdAsync(id) ?? throw new NotFoundException("Category not found.");
        if (await repository.HasArticlesAsync(id))
            throw new OperationNotAllowedException("A category that still contains articles cannot be deleted.");

        repository.Delete(category);
        await unitOfWork.SaveChangesAsync();
    }

    private async Task<string> UniqueSlugAsync(string name, int? excludeId)
    {
        var baseSlug = SlugHelper.GenerateSlug(name);
        var candidate = baseSlug;
        var counter = 2;
        while (await repository.SlugExistsAsync(candidate, excludeId))
            candidate = $"{baseSlug}-{counter++}";
        return candidate;
    }

    private static CategoryDto ToDto(Category c) => new() { Id = c.Id, Name = c.Name, Slug = c.Slug };
}
