using AutoMapper;
using MediatR;
using FinancialSuite.Application.DropDownCategory;
using Microsoft.Extensions.Logging;
using FinancialSuite.Domain.Exceptions;
using FinancialSuite.Domain.Repositories;

namespace FinancialSuite.Application.DropDownCategory.Commands.Delete
{
    public class DeleteDropDownCategoryCommandHandler(ILogger<DeleteDropDownCategoryCommandHandler> logger, IMapper mapper, IDropDownCategoryRepository repository, IDropDownDetailsRepository detailsRepository) : IRequestHandler<DeleteDropDownCategoryCommand>
    {
        public async Task Handle(DeleteDropDownCategoryCommand request, CancellationToken cancellationToken)
        {
            var id = request.Id;
            var data = await repository.GetByIdAsync(id) ??
                       throw new NotFoundException(nameof(DropDownCategory), id.ToString());

            DropDownGuard.EnsureCanToggleOrDelete(data);
            await DropDownGuard.EnsureNotInUseAsync(detailsRepository, (data.DropDownDetails ?? new List<Domain.Entities.DropDownDetail>()).Select(x => x.DropDownDetailId), data.DropDownCategoryId);

            await repository.DeleteAsync(data);
        }
    }
}
