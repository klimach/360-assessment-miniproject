using Assessment.Application.Cycles;
using Assessment.Application.Cycles.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;

namespace Assessment.UnitTests.Cycles
{
    public class AssignmentMatrixGeneratorTests
    {
        private const int CycleId = 7;
        private const int Svitlana = 1;
        private const int Olena = 2;
        private const int Andrii = 3;
        private const int Maria = 4;
        private const int Ivan = 5;

        private readonly AssignmentMatrixGenerator generator = new();

        private static Employee Employee(int id, string name, int? managerId = null, bool isAdmin = false) =>
            new() { Id = id, FullName = name, Email = $"{id}@test.com", PasswordHash = "hash", ManagerId = managerId, IsAdmin = isAdmin };

        private static List<Employee> DemoEmployees() =>
        [
            Employee(Svitlana, "Світлана", isAdmin: true),
            Employee(Olena, "Олена"),
            Employee(Andrii, "Андрій", Olena),
            Employee(Maria, "Марія", Olena),
            Employee(Ivan, "Іван", Olena)
        ];

        private static HashSet<(int Reviewer, int Reviewee, Relation Relation)> Pairs(IEnumerable<Assignment> assignments) =>
            assignments.Select(a => (a.ReviewerId, a.RevieweeId, a.Relation)).ToHashSet();

        [Fact]
        public void Generate_OnDemoHierarchy_Returns16AssignmentsWithExpectedPairs()
        {
            var result = generator.Generate(CycleId, DemoEmployees());

            var expected = new HashSet<(int, int, Relation)>
            {
                (Olena, Olena, Relation.Self),
                (Andrii, Andrii, Relation.Self),
                (Maria, Maria, Relation.Self),
                (Ivan, Ivan, Relation.Self),

                (Olena, Andrii, Relation.Manager),
                (Olena, Maria, Relation.Manager),
                (Olena, Ivan, Relation.Manager),

                (Andrii, Olena, Relation.Subordinate),
                (Maria, Olena, Relation.Subordinate),
                (Ivan, Olena, Relation.Subordinate),

                (Maria, Andrii, Relation.Peer),
                (Ivan, Andrii, Relation.Peer),
                (Andrii, Maria, Relation.Peer),
                (Ivan, Maria, Relation.Peer),
                (Andrii, Ivan, Relation.Peer),
                (Maria, Ivan, Relation.Peer)
            };

            Assert.Equal(16, result.Count);
            Assert.Equal(expected, Pairs(result));
            Assert.All(result, a =>
            {
                Assert.Equal(CycleId, a.CycleId);
                Assert.Null(a.SubmittedAt);
            });
        }

        [Fact]
        public void Generate_OnDemoHierarchy_HasExpectedRelationDistribution()
        {
            var counts = generator.Generate(CycleId, DemoEmployees())
                .GroupBy(a => a.Relation)
                .ToDictionary(g => g.Key, g => g.Count());

            Assert.Equal(4, counts[Relation.Self]);
            Assert.Equal(3, counts[Relation.Manager]);
            Assert.Equal(3, counts[Relation.Subordinate]);
            Assert.Equal(6, counts[Relation.Peer]);
        }

        [Fact]
        public void Generate_ExcludesAdminFromReviewersAndReviewees()
        {
            var result = generator.Generate(CycleId, DemoEmployees());

            Assert.DoesNotContain(result, a => a.ReviewerId == Svitlana || a.RevieweeId == Svitlana);
        }

        [Fact]
        public void Generate_EmployeesWithoutManager_AreNotPeers()
        {
            var result = generator.Generate(CycleId, [Employee(10, "Перший"), Employee(11, "Другий")]);

            Assert.DoesNotContain(result, a => a.Relation == Relation.Peer);
            Assert.Equal(
                new HashSet<(int, int, Relation)> { (10, 10, Relation.Self), (11, 11, Relation.Self) },
                Pairs(result));
        }

        [Fact]
        public void Generate_ManagerOfManager_DoesNotReview()
        {
            var result = generator.Generate(CycleId,
            [
                Employee(10, "Директор"),
                Employee(11, "Керівник", 10),
                Employee(12, "Розробник", 11)
            ]);

            Assert.DoesNotContain(result, a => a.ReviewerId == 10 && a.RevieweeId == 12);
            Assert.DoesNotContain(result, a => a.ReviewerId == 12 && a.RevieweeId == 10);
        }

        [Fact]
        public void Generate_AdminManager_ProducesNoManagerOrSubordinateRelations()
        {
            var result = generator.Generate(CycleId,
            [
                Employee(10, "Адмін", isAdmin: true),
                Employee(11, "Перший", 10),
                Employee(12, "Другий", 10)
            ]);

            Assert.DoesNotContain(result, a => a.Relation is Relation.Manager or Relation.Subordinate);
            Assert.Equal(
                new HashSet<(int, int, Relation)>
                {
                    (11, 11, Relation.Self),
                    (12, 12, Relation.Self),
                    (12, 11, Relation.Peer),
                    (11, 12, Relation.Peer)
                },
                Pairs(result));
        }
    }
}
