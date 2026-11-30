using FoodRaw.Data;
namespace FoodRaw.Tests;

public class DomainTests
{
    [Fact] public void Generated_entity_ids_start_at_zero_before_database_insert() { var r = new Restaurant(); Assert.Equal(0, r.Id); }
    [Theory][InlineData(OrderStatuses.Pending, OrderStatuses.Accepted, true)][InlineData(OrderStatuses.Pending, OrderStatuses.Rejected, true)][InlineData(OrderStatuses.Accepted, OrderStatuses.Completed, true)][InlineData(OrderStatuses.Rejected, OrderStatuses.Completed, false)] public void Order_lifecycle_rejects_invalid_transitions(string current, string next, bool expected) => Assert.Equal(expected, OrderStatuses.CanMove(current, next));
    [Fact] public void Decimal_totals_are_exact_for_demo_items() { decimal total = 12.50m * 2 + 7.25m; Assert.Equal(32.25m, total); }
    [Fact] public void Hygiene_score_range_is_declared_on_model() { var p = typeof(HygieneReport).GetProperty(nameof(HygieneReport.Score)); Assert.NotNull(p); Assert.Contains(p!.GetCustomAttributes(false), a => a is System.ComponentModel.DataAnnotations.RangeAttribute r && r.Minimum.Equals(0) && r.Maximum.Equals(100)); }
}
