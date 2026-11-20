using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // 🔫 조종실 포구 — 무기마다 모양 · 개수가 다르다 (09-24 사장님 「조종선에서 쏜다」 · 시안 DbsvFEEy1K5ddbZsM61B2y)
        // 시안 화면(1280×720) 좌표로 (x, y, 포신 길이) 셋씩. 화면 아래 가운데 = (640, 720)
        public static readonly double[][] Mounts = {
            new double[] { 640, 654, 52 },                                                   // 집게 빔 — 큰 집게 포 하나
            new double[] { 598, 650, 74, 682, 650, 74 },                                     // 레이저 — 가는 장포신 둘 (선체 안쪽)
            new double[] { 640, 586, 0 },                                                    // 번개 — 테슬라 코일 탑
            new double[] { 640, 660, 50 },                                                   // 청소기 — 넓은 흡입구
            new double[] { 622, 640, 24, 658, 640, 24, 622, 664, 24, 658, 664, 24 },         // 기뢰 — 박격포 넷
            new double[] { 640, 654, 58 },                                                   // 냉동 빔 — 냉각 노즐
            PodMounts(),                                                                     // 분열탄 — 로켓 포드 열
            new double[] { 640, 656, 60 },                                                   // 자석 — 말굽
            new double[] { 640, 660, 108 },                                                  // 레일건 — 긴 레일
        };
        static double[] PodMounts() { var m = new List<double>(); for (int r = 0; r < 2; r++) for (int c = 0; c < 5; c++) { m.Add(596 + c * 22); m.Add(630 + r * 22); m.Add(9); } return m.ToArray(); }
        // 📷 10-10 궤도 확장 때 카메라는 넓어진 만큼의 절반만 물러난다 — 테가 화면에서 커져 「넓어졌다」가 보이고, 잔해는 덜 작아진다 (시안 CCmZGdDP3devVa5uT5W4gU)
        public double ViewHalfAt(double widen) => MapLegacy ? Math.Min(7 * Math.Max(1, widen - 0.6), Math.Max(3.8, (Orbits[S.orbit].bo + BoAt(widen)) / 2 * 0.0145)) * 1.1 : Math.Max(3.4, (BoAt(widen) * Tilt + 37) * 0.022);   // 🗺 11-13 띠 위아래가 화면에 딱 차게 — 폭 1 이면 전과 같다(지구 4.72) · 새 게임 3.76 · 지구 끝 11.5 (전: 절반만 물러남 · 상한 7~10.5)   // ◆ 광역 궤도(폭 2.1)면 상한 7 → 10.5 (GPT)
        public double ViewHalf => ViewHalfAt(Widen);   // SweepGame 카메라 크기와 같은 식 (월드 단위, 화면 절반 높이) — 계기판 몫 10% 물림
        public const double TurS = 1.4;                                        // 포구 크기 (시안보다 1.4배 — 09-24 작아 보였다)
        public double MountK => 100 * ViewHalf / 720 * TurS;                   // 시안 1px → 시뮬 px
        public int MountCount(int w) => Mounts[Math.Min(w, Mounts.Length - 1)].Length / 3;
        public void MountPx(int w, int i, out double bx, out double by, out double tx, out double ty)
        {
            var m = Mounts[Math.Min(w, Mounts.Length - 1)]; i %= m.Length / 3; double k = MountK;
            bx = EX + (m[i * 3] - 640) * k; by = EY + ViewHalf * 1.1 * 50 - (720 - m[i * 3 + 1]) * k;   // 화면 아래 가운데 기준으로 TurS배   // 카메라가 0.1 내려가 있다
            double L = m[i * 3 + 2] * k, dx = (R != null ? R.ax : EX) - bx, dy = (R != null ? R.ay : EY) - by, d = Math.Sqrt(dx * dx + dy * dy) + 1e-6;
            tx = bx + dx / d * L; ty = by + dy / d * L;
        }
        public double ShipX { get { MountPx(Weapon, 0, out _, out _, out var x, out _); return x; } }
        public double ShipY { get { MountPx(Weapon, 0, out _, out _, out _, out var y); return y; } }
    }
}
