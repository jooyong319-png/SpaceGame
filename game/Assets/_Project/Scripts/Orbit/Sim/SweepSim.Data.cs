using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 📋 정해진 표 — 잔해 종류 · 행성 · 트리 칸 · 트리 자리 · 청구서 · 경력 · 영구 강화 · 배 · 의뢰 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 잔해 일곱 (§3-1)
        public struct DType { public string name; public int hp; public double val, r; public bool heavy, big; }
        public const double JunkSize = 1.3;                                  // 🧹 10-25 사장님 「잔해물들 크기를 좀 키우자」 — 판정 반지름 · 그림 같이 (그림은 r 을 따라간다)
        public static readonly DType[] Types =
        {
            new DType { name = Loc.T("조각"),      hp = 2,  val = 1,   r = 4 * JunkSize },
            new DType { name = Loc.T("죽은 위성"), hp = 4,  val = 6,   r = 7 * JunkSize },
            new DType { name = Loc.T("로켓 동체"), hp = 7,  val = 14,  r = 9 * JunkSize,  heavy = true },
            new DType { name = Loc.T("금고 위성"), hp = 6,  val = 40,  r = 8 * JunkSize },
            new DType { name = Loc.T("연료통"),    hp = 1,  val = 0,   r = 6 * JunkSize },
            new DType { name = Loc.T("폭발 탱크"), hp = 1,  val = 2,   r = 6 * JunkSize },
            new DType { name = Loc.T("큰 잔해"),   hp = 30, val = 180, r = 17 * JunkSize, big = true },
        };
        public const int Chip = 0, Sat = 1, Rocket = 2, Vault = 3, Fuel = 4, Tank = 5, Big = 6;
        static bool IsHost(int k) => k == Sat || k == Rocket || k == Vault || k == Big;

    }
}
