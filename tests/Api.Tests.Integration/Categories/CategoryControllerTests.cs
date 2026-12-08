using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Category;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Categories;
using Xunit;

namespace Api.Tests.Integration.Categories;

public class CategoryControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Category _firstTestCategory;
    private readonly Category _secondTestCategory;
    private readonly Category _thirdTestCategory;
    private readonly Category _fourthTestCategory;
    private readonly Category _fifthTestCategory;
    
    private readonly string _notExistCategoryRoute;
    private readonly string _categoryRoute;
    private readonly string _existCategoryRoute;
    
    public CategoryControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _firstTestCategory = CategoriesTestData.FirstTestCategory();
        _secondTestCategory = CategoriesTestData.SecondTestCategory();
        _thirdTestCategory = CategoriesTestData.ThirdTestCategory();
        _fourthTestCategory = CategoriesTestData.FourthTestCategory();
        _fifthTestCategory = CategoriesTestData.FifthTestCategory();
        
        _notExistCategoryRoute = $"categories/{_fourthTestCategory.Id.Value}";
        _categoryRoute = "categories";
        _existCategoryRoute = $"categories/{_secondTestCategory.Id.Value}";
    }

    [Fact]
    public async Task ShouldGetCategories()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync(_categoryRoute);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();

        var responseDto = await response.Content.ReadFromJsonAsync<List<CategoryDto>>();

        responseDto.Should().NotBeNull();
        responseDto.Should().HaveCount(2);

        responseDto.Should().BeEquivalentTo(new[]
        {
            CategoryDto.FromDomainModel(_secondTestCategory),
            CategoryDto.FromDomainModel(_fifthTestCategory),
        },
        options => options.Excluding(category => category.CreatedAt));
        
        responseDto![0].CreatedAt.Should().BeCloseTo(_secondTestCategory.CreatedAt, TimeSpan.FromMicroseconds(10));
        responseDto[1].CreatedAt.Should().BeCloseTo(_fifthTestCategory.CreatedAt, TimeSpan.FromMicroseconds(10));
    }

    [Fact]
    public async Task ShouldGetCategory()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync(_existCategoryRoute);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();

        var responseDto = await response.Content.ReadFromJsonAsync<CategoryDto>();

        responseDto.Should().NotBeNull();

        responseDto.Should().BeEquivalentTo(
            CategoryDto.FromDomainModel(_secondTestCategory),
            options => options.Excluding(category => category.CreatedAt));

        responseDto!.CreatedAt.Should().BeCloseTo(_secondTestCategory.CreatedAt, TimeSpan.FromMicroseconds(10));
    }

    [Fact]
    public async Task ShouldNotGetCategoryBecauseNotExists()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync(_notExistCategoryRoute);
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldCreateCategory()
    {
        // Arrange
        var request = new CreateCategoryDto(Name: _firstTestCategory.Name);

        // Act
        var response = await Client.PostAsJsonAsync(_categoryRoute, request);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();

        var responseDto = await response.Content.ReadFromJsonAsync<CategoryDto>();

        responseDto.Should().NotBeNull();
        responseDto.Id.Should().NotBeEmpty();
        responseDto.Name.Should().Be(_firstTestCategory.Name);

        var dbCategory = await Context.Categories.FirstOrDefaultAsync(x => x.Id == new CategoryId(responseDto.Id));

        dbCategory.Should().NotBeNull();
        dbCategory.Name.Should().Be(_firstTestCategory.Name);
    }

    [Fact]
    public async Task ShouldNotCreateCategoryBecauseNameAlreadyExists()
    {
        // Arrange
        var request = new CreateCategoryDto(Name: _secondTestCategory.Name);

        // Act
        var response = await Client.PostAsJsonAsync(_categoryRoute, request);

        // Assert
        response.IsSuccessStatusCode.Should().BeFalse();
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        Context.Categories
            .Single(x => x.Name == _secondTestCategory.Name)
            .Id.Should().Be(_secondTestCategory.Id);
    }

    [Fact]
    public async Task ShouldNotCreateCategoryBecauseNotValid()
    {
        // Arrange
        var request = new CreateCategoryDto(Name: "");

        // Act
        var response = await Client.PostAsJsonAsync(_categoryRoute, request);

        // Assert
        response.IsSuccessStatusCode.Should().BeFalse();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        Context.Categories.Any(x => x.Name == request.Name).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldUpdateCategory()
    {
        // Arrange
        var request = new UpdateCategoryDto(Name: _thirdTestCategory.Name);

        // Act
        var response = await Client.PutAsJsonAsync(_existCategoryRoute, request);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();

        var responseDto = await response.Content.ReadFromJsonAsync<CategoryDto>();

        responseDto.Should().NotBeNull();
        responseDto.Id.Should().Be(_secondTestCategory.Id.Value);
        responseDto.Name.Should().Be(_thirdTestCategory.Name);

        var dbCategory = await Context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == _secondTestCategory.Id);

        dbCategory.Should().NotBeNull();
        dbCategory.Name.Should().Be(_thirdTestCategory.Name);
    }

    [Fact]
    public async Task ShouldNotUpdateCategoryBecauseNameAlreadyExists()
    {
        // Arrange
        var request = new UpdateCategoryDto(Name: _fifthTestCategory.Name);

        // Act
        var response = await Client.PutAsJsonAsync(_existCategoryRoute, request);

        // Assert
        response.IsSuccessStatusCode.Should().BeFalse();
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbCategory = await Context.Categories
            .AsNoTracking()
            .SingleAsync(x => x.Id == _secondTestCategory.Id);

        dbCategory.Name.Should().Be(_secondTestCategory.Name);
    }

    [Fact]
    public async Task ShouldNotUpdateCategoryBecauseNotValid()
    {
        // Arrange
        var request = new UpdateCategoryDto(Name: "");

        // Act
        var response = await Client.PutAsJsonAsync(_existCategoryRoute, request);

        // Assert
        response.IsSuccessStatusCode.Should().BeFalse();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var dbCategory = await Context.Categories
            .AsNoTracking()
            .SingleAsync(x => x.Id == _secondTestCategory.Id);

        dbCategory.Name.Should().Be(_secondTestCategory.Name);
    }

    [Fact]
    public async Task ShouldNotUpdateCategoryBecauseNotExists()
    {
        // Arrange
        var request = new UpdateCategoryDto(Name: _thirdTestCategory.Name);

        // Act
        var response = await Client.PutAsJsonAsync(_notExistCategoryRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldDeleteCategory()
    {
        // Arrange

        // Act
        var response = await Client.DeleteAsync(_existCategoryRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var categoryExists = await Context.Categories.AnyAsync(x => x.Id == _secondTestCategory.Id);

        categoryExists.Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteCategoryBecauseNotExists()
    {
        // Arrange

        // Act
        var response = await Client.DeleteAsync(_notExistCategoryRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public async Task InitializeAsync()
    {
        await Context.Categories.AddRangeAsync( _secondTestCategory, _fifthTestCategory);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        var categoryIds = new[]
        {
            _firstTestCategory.Id,
            _secondTestCategory.Id,
            _thirdTestCategory.Id,
            _fourthTestCategory.Id,
            _fifthTestCategory.Id
        };

        var categories = await Context.Categories.Where(x => categoryIds.Contains(x.Id)).ToListAsync();

        Context.Categories.RemoveRange(categories);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }
}