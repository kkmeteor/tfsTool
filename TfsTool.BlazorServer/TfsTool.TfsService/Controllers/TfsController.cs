using System;
using System.Collections.Generic;
using System.Web.Http;
using TfsTool.TfsService.Models;
using TfsTool.TfsService.Services;

namespace TfsTool.TfsService.Controllers
{
    /// <summary>
    /// TFS 操作 API 控制器（内部服务，供 .NET 8 API 代理调用）
    /// </summary>
    [RoutePrefix("api/tfs")]
    public class TfsController : ApiController
    {
        private readonly TfsComparisonService _comparisonService;
        private readonly TfsMergeService _mergeService;

        public TfsController()
        {
            _comparisonService = new TfsComparisonService();
            _mergeService = new TfsMergeService();
        }

        [HttpPost]
        [Route("compare")]
        public IHttpActionResult CompareChangesets([FromBody] CompareRequest request)
        {
            try
            {
                var result = _comparisonService.CompareChangesets(
                    request.TfsUrl,
                    request.SourceProjectPath,
                    request.SourceProjectName,
                    request.TargetProjectPath,
                    request.TargetProjectName,
                    request.StartDate,
                    request.EndDate);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        [HttpPost]
        [Route("mergecandidates")]
        public IHttpActionResult GetMergeCandidates([FromBody] MergeCandidatesRequest request)
        {
            try
            {
                var result = _mergeService.GetMergeCandidateInfos(
                    request.TfsUrl,
                    request.SourcePath,
                    request.TargetPath);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        [HttpGet]
        [Route("projects")]
        public IHttpActionResult GetProjects([FromUri] string config, [FromUri] string tfsUrl)
        {
            try
            {
                var projects = _comparisonService.LoadProjectsFromConfig(config);
                return Ok(projects);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        [HttpGet]
        [Route("health")]
        public IHttpActionResult Health()
        {
            return Ok(new { Status = "Healthy", Time = DateTime.Now, Service = "TfsService" });
        }
    }
}
