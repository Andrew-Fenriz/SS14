using Content.Server.Body.Systems;
using Content.Shared.Atmos;
using Content.Shared.Medical.Cryogenics;

namespace Content.Server.Medical
{
    public sealed partial class CryoPodSystem
    {
        #region Atmos handlers

        [SubscribeLocalEvent]
        private void OnGetAir(EntityUid uid, InsideCryoPodComponent component, ref AtmosExposedGetAirEvent args)
        {
            if (_containerAir.TryGetAir(Transform(uid).ParentUid, out var air))
            {
                args.Gas = air;
                args.Handled = true;
            }
        }

        [SubscribeLocalEvent]
        private void OnInhaleLocation(EntityUid uid, InsideCryoPodComponent component, InhaleLocationEvent args)
        {
            if (_containerAir.TryGetAir(Transform(uid).ParentUid, out var air))
            {
                args.Gas = air;
            }
        }

        [SubscribeLocalEvent]
        private void OnExhaleLocation(EntityUid uid, InsideCryoPodComponent component, ExhaleLocationEvent args)
        {
            if (_containerAir.TryGetAir(Transform(uid).ParentUid, out var air))
            {
                args.Gas = air;
            }
        }

        #endregion
    }
}
