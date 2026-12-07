using BizFlow360.Application.Common.Models;
using FluentAssertions;
using Xunit;

namespace BizFlow360.Tests.Common;

public class ApiResponseTests
{
    [Fact]
    public void ApiResponse_Ok_ShouldHaveSuccessTrueAndData()
    {
        var response = ApiResponse<string>.Ok("sample-data", "Operation completed.");

        response.Success.Should().BeTrue();
        response.Data.Should().Be("sample-data");
        response.Message.Should().Be("Operation completed.");
        response.Errors.Should().BeEmpty();
    }

    [Fact]
    public void ApiResponse_Fail_ShouldHaveSuccessFalseAndErrors()
    {
        var response = ApiResponse.Fail("Critical failure occurred.");

        response.Success.Should().BeFalse();
        response.Errors.Should().ContainSingle().Which.Should().Be("Critical failure occurred.");
    }
}
