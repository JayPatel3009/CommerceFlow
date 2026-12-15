using CommerceFlow.BuildingBlocks;

namespace CommerceFlow.BuildingBlocks.Tests;

public sealed class CorrelationIdAccessorTests
{
    [Fact]
    public void BeginScope_restores_the_previous_id_when_the_scope_ends()
    {
        var accessor = new AsyncLocalCorrelationIdAccessor();

        using (accessor.BeginScope("outer"))
        {
            accessor.CorrelationId.Should().Be("outer");

            using (accessor.BeginScope("inner"))
            {
                accessor.CorrelationId.Should().Be("inner");
            }

            accessor.CorrelationId.Should().Be("outer");
        }

        accessor.CorrelationId.Should().BeNull();
    }

    [Fact]
    public void BeginScope_rejects_a_blank_id()
    {
        var accessor = new AsyncLocalCorrelationIdAccessor();

        var act = () => accessor.BeginScope(" ");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void A_second_accessor_does_not_see_another_accessors_scope()
    {
        var first = new AsyncLocalCorrelationIdAccessor();
        var second = new AsyncLocalCorrelationIdAccessor();

        using (first.BeginScope("one"))
        {
            second.CorrelationId.Should().BeNull();
        }
    }
}
