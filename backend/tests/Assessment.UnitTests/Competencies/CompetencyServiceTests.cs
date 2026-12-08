using Assessment.Infrastructure.Repositories;
using Assessment.Application.Common.Exceptions;
using Assessment.Infrastructure.Persistence;
using Assessment.Application.Competencies;
using Assessment.Application.Competencies.Contracts;
using Assessment.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Assessment.UnitTests.Competencies
{
    public class CompetencyServiceTests
    {
        private readonly AppDbContext db;
        private readonly CompetencyService svc;

        public CompetencyServiceTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            db = new AppDbContext(options);
            svc = new CompetencyService(new CompetencyRepository(db), new UnitOfWork(db));
        }

        [Fact]
        public async Task Create_ReturnsCreatedCompetency_AndSavesIt()
        {
            var result = await svc.CreateAsync(new CreateCompetencyRequest("Комунікація"));

            Assert.True(result.Id > 0);
            Assert.Equal("Комунікація", result.Name);
            Assert.Equal(1, await db.Competencies.CountAsync());
        }

        [Fact]
        public async Task Create_TrimsName()
        {
            var result = await svc.CreateAsync(new CreateCompetencyRequest("  Лідерство  "));

            Assert.Equal("Лідерство", result.Name);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Create_Throws_WhenNameIsEmptyOrWhitespace(string name)
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateCompetencyRequest(name)));

            Assert.True(ex.Errors.ContainsKey("Name"));
        }

        [Fact]
        public async Task Create_Throws_WhenNameLongerThan100()
        {
            var name = new string('a', 101);

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateCompetencyRequest(name)));

            Assert.True(ex.Errors.ContainsKey("Name"));
        }

        [Fact]
        public async Task Create_Allows_NameOfExactly100Characters()
        {
            var name = new string('a', 100);

            var result = await svc.CreateAsync(new CreateCompetencyRequest(name));

            Assert.Equal(name, result.Name);
        }

        [Fact]
        public async Task Create_Throws_WhenNameAlreadyExists()
        {
            db.Competencies.Add(new Competency { Name = "Комунікація" });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(
                () => svc.CreateAsync(new CreateCompetencyRequest("Комунікація")));
        }

        [Theory]
        [InlineData("комунікація")]
        [InlineData("КОМУНІКАЦІЯ")]
        [InlineData("  Комунікація  ")]
        public async Task Create_Throws_WhenNameExistsInDifferentCaseOrWithSpaces(string name)
        {
            db.Competencies.Add(new Competency { Name = "Комунікація" });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(
                () => svc.CreateAsync(new CreateCompetencyRequest(name)));
        }

        [Fact]
        public async Task Create_Allows_DifferentNames()
        {
            db.Competencies.Add(new Competency { Name = "Комунікація" });
            await db.SaveChangesAsync();

            var result = await svc.CreateAsync(new CreateCompetencyRequest("Відповідальність"));

            Assert.Equal("Відповідальність", result.Name);
            Assert.Equal(2, await db.Competencies.CountAsync());
        }

        [Fact]
        public async Task GetAll_ReturnsCompetenciesSortedByName()
        {
            db.Competencies.AddRange(
                new Competency { Name = "Комунікація" },
                new Competency { Name = "Відповідальність" },
                new Competency { Name = "Лідерство" });
            await db.SaveChangesAsync();

            var result = await svc.GetAllAsync();

            Assert.Equal(
                ["Відповідальність", "Комунікація", "Лідерство"],
                result.Select(c => c.Name));
        }

        [Fact]
        public async Task GetAll_ReturnsEmptyList_WhenNoCompetencies()
        {
            var result = await svc.GetAllAsync();

            Assert.Empty(result);
        }
    }
}
