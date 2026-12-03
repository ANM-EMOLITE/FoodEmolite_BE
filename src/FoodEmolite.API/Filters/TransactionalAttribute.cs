using FoodEmolite.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FoodEmolite.API.Filters;

/// <summary>Chạy cả action trong một transaction: lỗi hoặc IsSuccess = false thì huỷ toàn bộ.</summary>
public class TransactionalAttribute : TypeFilterAttribute
{
    public TransactionalAttribute() : base(typeof(TransactionalFilter))
    {
    }
}

public class TransactionalFilter : IAsyncActionFilter
{
    private readonly IUnitOfWork _unitOfWork;

    public TransactionalFilter(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        await _unitOfWork.BeginTransactionAsync();

        var executed = await next();
        var value = (executed.Result as ObjectResult)?.Value;
        var failed = executed.Exception != null
            || value?.GetType().GetProperty("IsSuccess")?.GetValue(value) is false;

        if (failed)
            await _unitOfWork.RollbackAsync();
        else
            await _unitOfWork.CommitAsync();
    }
}
