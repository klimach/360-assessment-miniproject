using Assessment.Domain.Entities;
using Assessment.Domain.Enums;

namespace Assessment.Api.Features.Cycles
{
    public class AssignmentMatrixGenerator : IAssignmentMatrixGenerator
    {
        public IReadOnlyList<Assignment> Generate(int cycleId, IEnumerable<Employee> employees)
        {
            var participants = employees.Where(e => !e.IsAdmin).ToList();
            var participantIds = participants.Select(e => e.Id).ToHashSet();
            var assignments = new List<Assignment>();

            foreach (var reviewee in participants)
            {
                assignments.Add(Create(cycleId, reviewee.Id, reviewee.Id, Relation.Self));

                if (reviewee.ManagerId is int managerId && participantIds.Contains(managerId))
                    assignments.Add(Create(cycleId, managerId, reviewee.Id, Relation.Manager));

                foreach (var subordinate in participants.Where(e => e.ManagerId == reviewee.Id))
                    assignments.Add(Create(cycleId, subordinate.Id, reviewee.Id, Relation.Subordinate));

                if (reviewee.ManagerId is not null)
                {
                    foreach (var peer in participants.Where(e => e.Id != reviewee.Id && e.ManagerId == reviewee.ManagerId))
                        assignments.Add(Create(cycleId, peer.Id, reviewee.Id, Relation.Peer));
                }
            }

            return assignments;
        }

        private static Assignment Create(int cycleId, int reviewerId, int revieweeId, Relation relation) =>
            new()
            {
                CycleId = cycleId,
                ReviewerId = reviewerId,
                RevieweeId = revieweeId,
                Relation = relation
            };
    }
}
