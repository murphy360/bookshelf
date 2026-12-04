using System.Linq;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles.BookImport;
using NzbDrone.Core.MediaFiles.Events;

namespace NzbDrone.Core.HealthCheck.Checks
{
    // Files a library rescan kept on the book an import linked them to, although their tags name another
    // book. Nothing was moved; each one is for the owner to check (since start-up).
    [CheckOn(typeof(AuthorScannedEvent))]
    public class RescanLinkConflictCheck : HealthCheckBase
    {
        private const int MaxListed = 5;

        private readonly IRescanLinkGuard _rescanLinkGuard;

        public RescanLinkConflictCheck(IRescanLinkGuard rescanLinkGuard, ILocalizationService localizationService)
            : base(localizationService)
        {
            _rescanLinkGuard = rescanLinkGuard;
        }

        public override HealthCheck Check()
        {
            var conflicts = _rescanLinkGuard.GetConflicts();

            if (conflicts.Count == 0)
            {
                return new HealthCheck(GetType());
            }

            var listed = string.Join("; ", conflicts.Take(MaxListed));

            if (conflicts.Count > MaxListed)
            {
                listed += " " + string.Format(_localizationService.GetLocalizedString("RescanLinkConflictsMore"), conflicts.Count - MaxListed);
            }

            return new HealthCheck(GetType(),
                HealthCheckResult.Warning,
                string.Format(_localizationService.GetLocalizedString("RescanLinkConflictsHealthCheckMessage"), listed));
        }
    }
}
