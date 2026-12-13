using System.Collections.Generic;
using NLog;
using NzbDrone.Core.DataAugmentation.Scene;

namespace NzbDrone.Core.DataAugmentation.Xem
{
    // XEM provides anime scene numbering mappings. Newspapers are date based, so no
    // scene numbering is applied. The proxy is still queried for scene mappings.
    public class XemService : ISceneMappingProvider
    {
        private readonly IXemProxy _xemProxy;
        private readonly Logger _logger;

        public XemService(IXemProxy xemProxy, Logger logger)
        {
            _xemProxy = xemProxy;
            _logger = logger;
        }

        public List<SceneMapping> GetSceneMappings()
        {
            return _xemProxy.GetSceneTvdbNames();
        }
    }
}
