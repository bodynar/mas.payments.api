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

    internal class GetMeterMeasurementQueryHandler : BaseQueryHandler<GetMeterMeasurementQuery, GetMeterMeasurementResponse>
    {
        private IRepository<MeterMeasurement> Repository { get; }

        public GetMeterMeasurementQueryHandler(
            IResolver resolver
        ) : base(resolver)
        {
            Repository = GetRepository<MeterMeasurement>();
        }

        public override async Task<GetMeterMeasurementResponse> HandleAsync(GetMeterMeasurementQuery query)
        {
            var item = await Repository
                .Where(new CommonSpecification<MeterMeasurement>(x => x.Id == query.Id))
                .Include(x => x.MeasurementType)
                .FirstOrDefaultAsync();

            return new GetMeterMeasurementResponse
            {
                Id = item.Id,
                Measurement = item.Measurement,
                Diff = item.Diff,
                Comment = item.Comment,
                DateYear = item.Date.Year,
                DateMonth = item.Date.Month,
                IsSent = item.IsSent,
                MeterMeasurementTypeId = item.MeterMeasurementTypeId,
                MeasurementTypeName = item.MeasurementType.Name,
            };
        }
    }
}