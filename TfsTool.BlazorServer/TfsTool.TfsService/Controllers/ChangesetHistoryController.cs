using System;
using System.Collections.Generic;
using System.Web.Http;
using TfsTool.TfsService.Models;
using TfsTool.TfsService.Services;

namespace TfsTool.TfsService.Controllers
{
    [RoutePrefix("api/changesethistory")]
    public class ChangesetHistoryController : ApiController
    {
        private readonly ChangesetHistoryService _historyService;

        public ChangesetHistoryController()
        {
            _historyService = new ChangesetHistoryService();
        }

        [HttpPost]
        [Route("query")]
        public IHttpActionResult QueryChangesets([FromBody] ChangesetHistoryRequest request)
        {
            try
            {
                var result = _historyService.GetChangesetHistory(
                    request.TfsUrl,
                    request.SourcePath,
                    request.StartDate,
                    request.EndDate);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }
    }

    public class ChangesetHistoryRequest
    {
        public string TfsUrl { get; set; }
        public string SourcePath { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
