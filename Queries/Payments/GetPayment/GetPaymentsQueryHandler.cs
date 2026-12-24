namespace MAS.Payments.Queries
{
    using System.Linq;
    using System.Threading.Tasks;

    using MAS.Payments.DataBase;
    using MAS.Payments.DataBase.Access;
    using MAS.Payments.Infrastructure;
    using MAS.Payments.Infrastructure.Query;
    using MAS.Payments.Infrastructure.Specification;

    using Microsoft.EntityFrameworkCore;

    internal class GetPaymentQueryHandler : BaseQueryHandler<GetPaymentQuery, GetPaymentResponse>
    {
        private IRepository<Payment> Repository { get; }

        public GetPaymentQueryHandler(
            IResolver resolver
        ) : base(resolver)
        {
            Repository = GetRepository<Payment>();
        }

        public override async Task<GetPaymentResponse> HandleAsync(GetPaymentQuery query)
        {
            var item = await Repository
                .Where(new CommonSpecification<Payment>(x => x.Id == query.Id))
                .Include(x => x.PaymentType)
                .FirstOrDefaultAsync();

            return new GetPaymentResponse
            {
                Id = item.Id,
                Amount = item.Amount,
                DateYear = item.Date.HasValue ? item.Date.Value.Year : 0,
                DateMonth = item.Date.HasValue ? item.Date.Value.Month : 0,
                Description = item.Description,
                PaymentType = item.PaymentType.Name,
                PaymentTypeId = item.PaymentTypeId,
            };
        }
    }
}