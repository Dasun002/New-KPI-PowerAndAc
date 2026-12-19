using System.Globalization;
using backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/platform-admin-analytics")]
    [Authorize(Policy = "AdminOnly")]
    public class PlatformAdminAnalyticsController : ControllerBase
    {
        private static readonly HashSet<byte> MonthlyDataPageIds = new()
        {
            1, 2, 3, 4, 6, 7, 8, 9, 10, 11
        };

        private readonly AppDbContext _db;

        public PlatformAdminAnalyticsController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int? year)
        {
            var selectedYear = year ?? DateTime.UtcNow.Year;
            if (selectedYear < 1 || selectedYear > short.MaxValue)
                return BadRequest("Year must be between 1 and 32767.");

            var monthlyRecordCounts = new Dictionary<(byte PageId, int Month), int>();
            var serviceFulfilmentCounts = await _db.ServiceFulfilmentKpiMetrics
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .GroupBy(row => row.Month)
                .Select(group => new { Month = (int)group.Key, Count = group.Count() })
                .ToListAsync();
            AddMonthlyCounts(monthlyRecordCounts, 2, serviceFulfilmentCounts.Select(row => (row.Month, row.Count)));

            var ipNwOpCounts = await _db.IpNwOpKpiMetrics
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .GroupBy(row => row.Month)
                .Select(group => new { Month = (int)group.Key, Count = group.Count() })
                .ToListAsync();
            AddMonthlyCounts(monthlyRecordCounts, 1, ipNwOpCounts.Select(row => (row.Month, row.Count)));

            var bbAnwCounts = await _db.BbAnwKpiNodes
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .GroupBy(row => row.Month)
                .Select(group => new { Month = (int)group.Key, Count = group.Count() })
                .ToListAsync();
            AddMonthlyCounts(monthlyRecordCounts, 3, bbAnwCounts.Select(row => (row.Month, row.Count)));

            var enterpriseCounts = await _db.EnterpriseKpiMetrics
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .GroupBy(row => row.Month)
                .Select(group => new { Month = group.Key, Count = group.Count() })
                .ToListAsync();
            AddMonthlyCounts(monthlyRecordCounts, 8, enterpriseCounts.Select(row => (row.Month, row.Count)));

            var otherOperatorCounts = await _db.OtherOperatorKpiMetrics
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .GroupBy(row => row.Month)
                .Select(group => new { Month = (int)group.Key, Count = group.Count() })
                .ToListAsync();
            AddMonthlyCounts(monthlyRecordCounts, 9, otherOperatorCounts.Select(row => (row.Month, row.Count)));

            var otherKpiCounts = await _db.OtherKpiMetrics
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .GroupBy(row => row.Month)
                .Select(group => new { Month = group.Key, Count = group.Count() })
                .ToListAsync();
            AddMonthlyCounts(monthlyRecordCounts, 10, otherKpiCounts.Select(row => (row.Month, row.Count)));

            var otnOp1Counts = await _db.OtnOp1Metrics
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .GroupBy(row => row.Month)
                .Select(group => new { Month = (int)group.Key, Count = group.Count() })
                .ToListAsync();
            AddMonthlyCounts(monthlyRecordCounts, 4, otnOp1Counts.Select(row => (row.Month, row.Count)));

            var otnOp2Counts = await _db.OtnOp2Metrics
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .GroupBy(row => row.Month)
                .Select(group => new { Month = (int)group.Key, Count = group.Count() })
                .ToListAsync();
            AddMonthlyCounts(monthlyRecordCounts, 4, otnOp2Counts.Select(row => (row.Month, row.Count)));

            AddParsedMonthCounts(monthlyRecordCounts, 6, await _db.MsanMtcData
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .Select(row => row.Month)
                .ToListAsync());
            AddParsedMonthCounts(monthlyRecordCounts, 6, await _db.SlbnMtcData
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .Select(row => row.Month)
                .ToListAsync());
            var ipnwMtcMonths = await _db.IpnwMtcData
                .AsNoTracking()
                .Where(row => row.Year == selectedYear.ToString())
                .Select(row => row.Month)
                .ToListAsync();
            AddParsedMonthCounts(monthlyRecordCounts, 6, ipnwMtcMonths);

            AddParsedMonthCounts(monthlyRecordCounts, 7, await _db.TowerMtcData
                .AsNoTracking()
                .Where(row => row.Year == selectedYear)
                .Select(row => row.Month)
                .ToListAsync());
            AddParsedMonthCounts(monthlyRecordCounts, 11, await _db.PowerAcPmData
                .AsNoTracking()
                .Where(row => row.Year == selectedYear.ToString())
                .Select(row => row.Month)
                .ToListAsync());

            var platformAssignments = await _db.PlatformKpiAssignments
                .AsNoTracking()
                .Where(assignment =>
                    MonthlyDataPageIds.Contains(assignment.PageId) &&
                    assignment.User != null &&
                    assignment.User.Role != null &&
                    assignment.User.Role.RoleName == "PlatformAdmin")
                .Select(assignment => new
                {
                    assignment.UserId,
                    AdminName = assignment.User!.Name,
                    ServiceId = assignment.User!.ServiceId,
                    assignment.PageId,
                    PlatformName = assignment.Page!.PageName
                })
                .ToListAsync();

            var auditEdits = await _db.PlatformDataEditLogs
                .AsNoTracking()
                .Where(edit => edit.Year == selectedYear &&
                    MonthlyDataPageIds.Contains(edit.PageId) &&
                    edit.User != null &&
                    edit.User.Role != null &&
                    edit.User.Role.RoleName == "PlatformAdmin")
                .Select(edit => new
                {
                    edit.UserId,
                    AdminName = edit.User!.Name,
                    ServiceId = edit.User!.ServiceId,
                    edit.PageId,
                    PlatformName = edit.Page!.PageName,
                    edit.Month,
                    edit.EditedAt
                })
                .ToListAsync();

            var platformAdmins = await _db.Users
                .AsNoTracking()
                .Where(user => user.Role != null && user.Role.RoleName == "PlatformAdmin")
                .Select(user => new { user.UserId, user.Name, user.ServiceId })
                .ToListAsync();
            var platformAdminByServiceId = platformAdmins
                .ToDictionary(user => user.ServiceId, StringComparer.OrdinalIgnoreCase);

            var powerAcLegacyEntries = await _db.PowerAcPmData
                .AsNoTracking()
                .Where(row => row.Year == selectedYear.ToString() && row.EnteredBy != null)
                .Select(row => new { row.EnteredBy, row.Month, row.UpdatedAt })
                .ToListAsync();

            var availableYears = await _db.PlatformDataEditLogs
                .AsNoTracking()
                .Select(edit => (int)edit.Year)
                .Distinct()
                .ToListAsync();
            var powerAcYears = await _db.PowerAcPmData
                .AsNoTracking()
                .Select(row => row.Year)
                .Distinct()
                .ToListAsync();
            foreach (var powerAcYear in powerAcYears)
            {
                if (int.TryParse(powerAcYear, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedYear))
                    availableYears.Add(parsedYear);
            }
            if (!availableYears.Contains(DateTime.UtcNow.Year))
                availableYears.Add(DateTime.UtcNow.Year);
            if (!availableYears.Contains(DateTime.UtcNow.Year + 1))
                availableYears.Add(DateTime.UtcNow.Year + 1);
            if (!availableYears.Contains(selectedYear))
                availableYears.Add(selectedYear);

            var rowDetails = platformAssignments
                .Concat(auditEdits.Select(edit => new
                {
                    edit.UserId,
                    edit.AdminName,
                    edit.ServiceId,
                    edit.PageId,
                    edit.PlatformName
                }))
                .GroupBy(row => new { row.UserId, row.PageId })
                .Select(group => group.First())
                .ToList();

            var powerAcActivity = powerAcLegacyEntries
                .Select(entry =>
                {
                    var serviceId = entry.EnteredBy?.Trim();
                    if (serviceId == null ||
                        !platformAdminByServiceId.TryGetValue(serviceId, out var editor) ||
                        !TryParseMonth(entry.Month, out var month))
                    {
                        return null;
                    }

                    return new
                    {
                        editor.UserId,
                        editor.Name,
                        editor.ServiceId,
                        PageId = (byte)11,
                        PlatformName = "Power & A/C",
                        Month = month,
                        entry.UpdatedAt
                    };
                })
                .Where(entry => entry != null)
                .ToList();

            rowDetails = rowDetails
                .Concat(powerAcActivity.Select(entry => new
                {
                    UserId = entry!.UserId,
                    AdminName = entry.Name,
                    ServiceId = entry.ServiceId,
                    PageId = entry.PageId,
                    PlatformName = entry.PlatformName
                }))
                .GroupBy(row => new { row.UserId, row.PageId })
                .Select(group => group.First())
                .ToList();

            var rows = rowDetails
                .OrderBy(row => row.AdminName)
                .ThenBy(row => row.PlatformName)
                .Select(row => new
                {
                    row.UserId,
                    adminName = row.AdminName,
                    serviceId = row.ServiceId,
                    pageId = row.PageId,
                    platformName = row.PlatformName,
                    months = Enumerable.Range(1, 12).Select(month =>
                    {
                        var latestAuditEdit = auditEdits
                            .Where(edit =>
                                edit.UserId == row.UserId &&
                                edit.PageId == row.PageId &&
                                edit.Month == month)
                            .OrderByDescending(edit => edit.EditedAt)
                            .FirstOrDefault();

                        var legacyPowerAcEdit = row.PageId == 11
                            ? powerAcActivity
                                .Where(edit => edit!.UserId == row.UserId && edit.Month == month)
                                .OrderByDescending(edit => edit!.UpdatedAt)
                                .FirstOrDefault()
                            : null;

                        var recordCount = monthlyRecordCounts.TryGetValue((row.PageId, month), out var count)
                            ? count
                            : 0;
                        return new
                        {
                            month,
                            submitted = recordCount > 0,
                            recordCount,
                            editorName = latestAuditEdit?.AdminName ??
                                legacyPowerAcEdit?.Name ??
                                (recordCount > 0 ? row.AdminName : null),
                            editedAt = latestAuditEdit?.EditedAt ?? legacyPowerAcEdit?.UpdatedAt
                        };
                    })
                })
                .ToList();

            return Ok(new
            {
                year = selectedYear,
                years = availableYears.OrderByDescending(value => value).ToList(),
                rows,
                historyNote = "Green means at least one saved record exists for that platform, year, and month; it does not confirm every required field is complete. The assigned Platform Admin is shown as editor unless an explicit editor record is available. Pages without month/year records are not included."
            });
        }

        private static void AddMonthlyCounts(
            Dictionary<(byte PageId, int Month), int> destination,
            byte pageId,
            IEnumerable<(int Month, int Count)> counts)
        {
            foreach (var (month, count) in counts)
            {
                if (month < 1 || month > 12)
                    continue;

                var key = (pageId, month);
                destination[key] = destination.TryGetValue(key, out var existing)
                    ? existing + count
                    : count;
            }
        }

        private static void AddParsedMonthCounts(
            Dictionary<(byte PageId, int Month), int> destination,
            byte pageId,
            IEnumerable<string?> monthValues)
        {
            var counts = monthValues
                .Select(value => TryParseMonth(value, out var month) ? month : 0)
                .Where(month => month > 0)
                .GroupBy(month => month)
                .Select(group => (Month: group.Key, Count: group.Count()));

            AddMonthlyCounts(destination, pageId, counts);
        }

        private static bool TryParseMonth(string? value, out int month)
        {
            month = 0;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out month))
                return month >= 1 && month <= 12;

            if (DateTime.TryParseExact(
                value,
                new[] { "MMMM", "MMM" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var parsed))
            {
                month = parsed.Month;
                return true;
            }

            return false;
        }
    }
}
