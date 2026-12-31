// 자동 생성: 버프 목록 (Cooldown = 재사용 대기 초, GMS83 마스터 레벨) (GMS 83 공개 데이터 maplestory.io — 마스터 레벨 지속 시간, 메랜과 다르면 설정 창에서 고치면 됨)
// 아이콘은 프로그램에 넣지 않음 (2026-11-30, 스토어 심사 대비 — 게임 그림을 exe 에 담지 않음). 사이트 /img/bufficons/<id>.png 에서 받아 %APPDATA%\MapleSquad\icons 에 둠 (Refresh).
static class BuffCatalog
{
    public class Entry { public string Group; public int Id; public string Name; public int Seconds; public int Cooldown; public string Icon; }
    public static readonly Entry[] All = {
        new Entry { Group = "전사 공통", Id = 1001003, Name = "아이언 바디", Seconds = 300, Icon = "" },
        new Entry { Group = "히어로", Id = 1101004, Name = "소드 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "히어로", Id = 1101005, Name = "액스 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "히어로", Id = 1101006, Name = "분노", Seconds = 160, Icon = "" },
        new Entry { Group = "히어로", Id = 1101007, Name = "파워 가드", Seconds = 90, Icon = "" },
        new Entry { Group = "히어로", Id = 1111002, Name = "콤보 어택", Seconds = 200, Icon = "" },
        new Entry { Group = "히어로", Id = 1121002, Name = "스탠스", Seconds = 300, Icon = "" },
        new Entry { Group = "히어로", Id = 1121010, Name = "인레이지", Seconds = 240, Cooldown = 360, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1201004, Name = "소드 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1201005, Name = "둔기 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1201006, Name = "위협", Seconds = 120, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1201007, Name = "파워 가드", Seconds = 90, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1221002, Name = "스탠스", Seconds = 300, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1301004, Name = "스피어 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1301005, Name = "폴암 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1301006, Name = "아이언 월", Seconds = 300, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1301007, Name = "하이퍼 바디", Seconds = 300, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1321002, Name = "스탠스", Seconds = 300, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1321007, Name = "비홀더", Seconds = 1200, Icon = "" },
        new Entry { Group = "아란", Id = 21001003, Name = "폴암 부스터", Seconds = 200, Icon = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAACXBIWXMAAA7EAAAOxAGVKw4bAAADdUlEQVR4nL2XjXGjMBCF5Zk0QAtcCXIJuRLkEuwScAmmBCgBSjiXEEo4taAScnprPbEIOZfMZLIztkB/79NqtcCL2dq7+Rk78EIDvL+9/f0R9ePx1zshCCDi1rZPB/kQ8vW8eLN4b/y8mNZZY9vWODW2bZoPAaZpMqfTSSBeviJOYamL4m9/bub4+2qMM1JPEPT/CMI5lyFezH+sFIewrDIBo2QdQKT4BATtQ4Ca+DR1kbw39tVKG0of21n/VYinADVxuhwl+3QRAD/Wc0s+C7ED0MEG0+KncTauc5t+FEA92jUEA5N9ayAZoBTGyku7uVdxc5fcv+nfz7INtTlKkCpAOaiMdgxefNhsA1fPexkbtcqtoLnKScsANWEYhdAOMVwzBmjsw3kglCFE+TlIBtBHjJMKSJz4Ot8fA+MWUMS2TW6HZ3CP3xznwFzYLs5BkBjOkrhgRFhjIA5EIHF/OTFXdkviEkjtejqYfOgd9AMwPQYogvT3RWIFHkn8KwDI0IgfB8iqTCMChAGgRL1d0y+jm6KE1UYvMHWb4LcAUunWzgwqiPI8QxxHDTadXQ5CXYdVApowGIv56HrRUbZ6QFybGt0KIWffbh82wYccByhx3ySfsh+2p4tAFKdwzgWhANg0Jm9gMM42I5tu5BYBDqt29ixtx5Sq0R/boMV1EgI408wG4NEQsjckapMbkYDoRkzc3c4iArH+OuY29AMEBbU4569uQQli/CNgdO7XxrhA2RdtwQPdmOHGBBBSPcptOt5twWJWQqu2gokFUBpMBxiz5rIs5nK57KCHYdjVVT1AkBx4bj1GWohZUUPgmisflOcuavx/AUqDJ2zX5jRdsw6wZa6Pzpz9vF1crAwqDlQe2D8q4Qlms8exe0BwCxBsevWl20P+M7v2ruu2AKXVgLglzJZ6C7j628BHchwf2wNT+bA+qq+XNWx3ADXh0p55AAa9eRl3Y8b7vq4K8B0WKi8ez+zbAfrr6t5zTFbjGO+RiJZ6/x2AZELb5PLz1mzOuQRcYCDGZ0XR7n3xNKwJ+i+48p6yIk7Lq5qG29GkDOhNkzLtCnDAt9oUv470m6425m/9ZVRarX7s4zPC7N8Dl/sdX0W4PNADhxMg4ufSYzKzKWGcJh+Ss5WJurN6Q04vGeDlOddGt1McfzoGDumD8Scsf57/A7wXgB38SWR1AAAAAElFTkSuQmCC" },
        new Entry { Group = "아란", Id = 21100005, Name = "콤보 드레인", Seconds = 120, Icon = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAACXBIWXMAAA7EAAAOxAGVKw4bAAADwklEQVR4nL1X0ZEqIRDEKhMgBV4IGMK+EDQEDeEuhDMEDUFDuA3BDeGRAiH46NlpdhbxPm+qrEUWpnuaYWC3bm1P9zu2YcMSeD4e/34Ffbf78yQJEhDwGIPL0+RS+eFJ8zHKM5Qn2zA7xlrS/tZH0LmXy82dTgchsbXgdSCcqIN4PLrpepV+OA46pgVnnwW3cwmO9hGB+Js7HA7PugSY4M0gp//hYLhc3Hg6rUi01oLbOS1J27d99zIoGKxLQpeDSrTgmEOzYy34igBf9gbR2qjaZSB4z9753fYGgX0wg7GWPxHrgWEOyNKgUOwQb+uAS+Pd+eDrTmBENgH5vzWbiACjYkho8QnfPsw+UuookJPLKVeWEwiYqJJRpGdQrt3C8DFTVvVC8WK4LznQgPfMJlOrAN5xqabO/JpjwAip9lcC6T7K0zfZTaOcAEm6xm30wS07pjWbuBmuh2FNgA7hAO2rbiOA0iFJ4NkSZNJZcCYhFDlqUSLO2OYAs58kPh6P6sROFBKff13cf9V5IIO+4fK9UgRm/YjSVK8lQBBZw9LmfmdEdhsOX9+VhIy/f0ofLZslgi+qhb4aqPdrAlZurvNoJvshrLahj0NNRLQteEqjy1QTO6n4YwK35XlZggBGcSGhWV3JlYghGotJ3H9UmdGmCfg01uVYqLkKLli5JVAKRNYNet7t5Mn1o+wS0f1cAXO669vj+p0hZP2RPLDK5DWBnjFxbGbnPLoSoIvDGmQaz/Ku0H6Z/5N1CWDNRpWXWS9tVSEnBTLn8tynwBxflqEGoQn+loCsjcgyb6ujHqmyvRR4PBfHHs6K4+vfBbC02YcxdbwQCdXXj6ehbDPNA8lcM1gcIUcV/J1ZEkwyBkef9VrXK0TyLCogWZA4SEKR0KcFoKNCbRfQ4UPHSFRBlhC+IrPfzedOVwEhoMdldMsFg8VG5C0AmUe1qiGFJ37N+1yjR5FilYwadRj2Rq9pTUDAQ5AKxVzAukE6KDHEBaxWM5NUrKIgSKuRa/QSpKrwooBNEDKV8uzW+5jFyV7RbXbL2cHSq2NsQbPyvyhQB6kDuZiW52DuipTVZjVrP99HE1BoMl+K0BzeK4H2QwJXKPYzEgtO58kthxm/BeoFBBFnb4DX9pKENIDj9sJ+OXK1qFRwXc/gYiXxGlCco42tAguBDb7VHiXR+Mpez9riYYHpLJcrVgjl2NkP9Wa1IiK+FkXu9wmfZni1oQKFxO55u92WWd67niUUkJpHnbvjm3lSmMZ5PMGpAG2DbzX3O1Y/z/8D5nvqTkSXjyMAAAAASUVORK5CYII=" },
        new Entry { Group = "아란", Id = 21101003, Name = "바디 프레셔", Seconds = 120, Icon = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAACXBIWXMAAA7EAAAOxAGVKw4bAAADN0lEQVR4nL1Xi42rMBDcSGmAFvxKgBJogZSQlEBKICWEEqCESwmhhOcWUkLO4zC8ZTEhuifdSHcQWO+M92ObvczxlN/BjjdawPN+//t+mMvi5fEQGfxDjnkm7fCQPDzPstEmPN9CUfx5UgQFRPI8d28H+sDsRwLvvWRlGa6D5JmLolwQ4jZ8ANdrJ6fTIYrYkzwLg0GwnHQ2kRP94OV6LKU4nOXeNXJqb1KNxLBLjdE4HqsQsU4Oh8NzVgPehM8ZUX4jvHi/Nca5bPbbFmGcHYAZ6cEcaGefjIIh1T4tFgIAEMAhYcW8A+1ImvL3VgDIYIxBhB6sZw+Suj7OoqDt9PhqpThnAmL+1EzhGIBzi8NlOSNNmhpr8z8TgMpNVS3zrIFZa3hXLWyaYHO+tAt/LtsoQoBp0EWGcN/CXyqUmFlVVXECiALsQG6LM4X9KGu1ZwnoLoMjCBna8+J9fmwm8neeLM8UAZ17XcGMQjOGHeT3+33mZAj2YWWTW95F8ss4e+1Pd5KuhSiAokjMYmJeEd725sX3S/I4++B8XF7FVU20t0XIDrEtHQVgY8HabokxGNUOxdhwzr1soipfBC4vpavLVSFlpgRgV8PGYo11Kn4CjKevhe++/ycAWyp2NWts2+0n+CgCCC+2VL60QtDnSBPyWxTFrA6GMUrMfx9qBf78cJPLkK4B4BEmPAnA2oBC5MuUkMlR9hKBoiNAzjZE2HUXWGIANcXs7vXDONsw02rsd00eF5dApElZ+TESoT2LsPA14ZneHzT5+lIcq9atLkYkT7Ugng2qWCGoUdGx4FI8zAQY6D0/rukjORcc3CMNBCOBK+8hInVWSEdA1o9PmpxgIeqrxpQaV1p3syPbIgL20BGX4dH5SeUfGBJrBG1YoHYb55FNI3kkS51gUus/r9eVnNMH/X18JNPGFXJpQjyzNZEhdCGuHceSAmy/At3XV7wihKiJulmekC7ncyS1IWZbfyQg1af6jM/3VfkqLlsHfJ8asynAHpVSQnSn6JbUQrSfLZ8UsMO3GhzleS7/g08IgbbtWTs7RiCIKJ5d18kW6rqettK1+y2QHP90DezwrSa/g+nz/Bv7VU1lexZXswAAAABJRU5ErkJggg==" },
        new Entry { Group = "아란", Id = 21111005, Name = "스노우 차지", Seconds = 200, Icon = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAACXBIWXMAAA7EAAAOxAGVKw4bAAADsklEQVR4nL1XgZGjMAx0Zq4BWuBKICUkJUAJSQlQApQAJUAJUAKUcLSQEvJawzqyY37+52ayP/cGx5ZWa1k2X8bH03wGJz5oAs95/vmI9/P5+0kSJGCdT4+Hfcmz1JuQJon3vsq4YVnNuq5mGiZzyS8mTVM7LzY2RN/3pigKS+JLO4dBYAgmaMOh85+xNd/XuyUxHIz1CMm8UsaSRJgD1igBo3jP+9pFEjovDkgQXdM5OxqXXShHAJMYOQwCMErjt/LmIvgb8DvtwDnna5sabwoQjEwb5noz+mszmLHMbatVYNQElepV3yEBTCRjTtJRsD3fOzO3myoggffYOIBESRA5sExTnMCkIodzkHisD5Okme1Di770kjoSaPGOfj2OSsI5lQCJUinhCCBzbfLIWnOdMGFznlgjVpE6d+ONPGolbKJeNoLoI3mANplL0SXQJLDmmIRI6LwW49xi92ZLtUzI4TmRf3W5RVbvJKAgCFJ6XSuWoxyILYV2Tsctkk+ME2Obe7/VSgkqEEb/RkAXGSYjFIDsdN7u6wnneGYf3sfdWdVMVg2QoPSwxy2q68RXzDkVGKUAXYvK2MXewahJRLf8LU1f5Ti7bb9P3eCTuOQ+AV3hALfPhQSgI0VbNWHBNp4iWgUEwR1ANTj7pYAqrwDWr73JNqwGl/na+bp0JkTVvJSgCnCOIMJqyELlCOjaDoA5AOcgkewR0vk8z57zRQK4F4VpusQpAUdUkCSoLp8dAV0ByRKTqACSsJDIYs6BTLZYKyccSFSST6PKfuZSqEA3daoQiQGSIGPK9xto5zoH4M9TwG4NFAn5AfmwZb/5FQnsrGpaTF2Xb8VIirWpTFCKMSF2LMduNf8KnoBw9nIuOTNtXt5KMZ2FhcgaQ32/40539vJg2WsH1j/NbnYco1+nVc6DxTueD0sxixHOcyqAWmBl3EuxJoGkI+i8FrJaMRxkc/taf5wz0UpI8BajgRONJIrr1XPKzLcByA4prp3px3HbuuI82euBdyMCibAShtLrGw8RSk+gb1FXNZBEH+YjB8ILiYanQCNFSBekmHMWHDyjj6ASaPGnyfI4D++X0SUgeqWEdh4S0q2GJqELXIgoAV0w7E7Y+7nWxBK5IXMME5Sy69uwPXGzzCeA7OddjVUKgFxDtU2O1X+2ekdoUO7wWq/rwAnfavg6Qg6UkatzLlkdShyLOgR2wxtkC+JGXGxzTlTAksDnEq/LIcqyNP+LI1t0jv90Dpz2D8ZPwH2e/wEKrQfM7nhFGQAAAABJRU5ErkJggg==" },
        new Entry { Group = "아란", Id = 21111001, Name = "스마트 넉백", Seconds = 120, Icon = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAACXBIWXMAAA7EAAAOxAGVKw4bAAADyElEQVR4nL1X4bGrLBAlM7cBvhJICaQEU4KWkJQQSzAlmBK0hFiClBBLeJZwvz3AIqAm982buftHBtg9Zw/Lql8itW/xO3bgQUzgexxfv4J+Oh2/mQQTsOBaq12neb6H8TTPm3uUlGEs5W03Vtd1oqoqS+Lrb8AZWKtmc5+Z6kAEPnskyrIMJL7EB2NwM82i0Avwfbgm+25FG4iByCcSbAmBWGY4boEzsI7kjueZyGBqei4k8tgrAgGMZNae/RY4A8dquI112AMSWI9JrGOrtQLYUNe9aJpyM8MYvH5UyXpz6Rwg7WESSWxKpL6vYwcCDD52L3GqjqK5lWmmKEByZPAiK1rMMQnhi5VVsOv3KHZTrgm8s7onQKUScKWk5zX766cCCfKwPk3ZfYwdCExmCpPM9NleVg7zNOEe0sBdSxCBvGEtM9TA+fqwMWMsKfTPFZgA4BXnFsTgE4FKqUiJScy5zw9slwCrMHbpPYbkhkBLrUU/GF8Ls1Vh3uiQefa7BBSd8aWEA6RfHHBlutvTzgs6EaydiRjb4I9u6I14EhCK7v7okxgLmSNhaIs1Tx8U2FMBAE8/n+/limdzvu9fcEsRkqwPygIO9f1M1/CZqFAW2mZ2I5kAlAdm8L3sERPzIAWl3xZh/GJiFVrqC5e2c0cByy4IgGEMnme/97LbJFBSF+upm5W+my0khFUgBmTjec42Bo9j/YhATmKeB9sZK6rojnoDrl8MaDO0V3IWx9N/oqU98JGyeAueECh0YZ+xdAxupkFcCfw1/rEAIKFV+q4AeBXtaVvXr2Jwd/64BXr/FpSFelu9CQn/njBUgAy+Z4iJ2LsKsPXDZMFZOsiITDpKBMDvQGBMTqnC+rqY11BHUGCbgEy7GMCRGQLFRzBQMFbhNToFqo01PoKJfPMaUFIL4xt3IIATLTTu1iNkColtMUXORRTMZI0nXmMfPibEvN0K20/ijh0dgfaZuyKBAwxE1D8cAccBOOJachK1YDIFaDOyZYMDB2RjedFUMK6upzCPsaH3Au+BknEcl3l6/pkCzAxnRHoU+IySdP/T7GLg/P+AwRsPCisImD81EN9hLH6bjchtJMkknb9nbswjrHftaJ/xVeW5GNhlbKgY0bTw3ZD2jjUB2kBffcRvTojgaBCwEesjEdkcste2mI2f4XMvksxjAgf8q7m/I8eQeTJjLhom4TIsxfHsgMdnS1ewjzLnb/9pJTms7wf8FWF4YAUsCfwu7ZtKnsOAT/E2jKnMojF9IRl+WRmRG4OzAmwH/8P4GxZ+z/8Hqlh2uc2hQ+YAAAAASUVORK5CYII=" },
        new Entry { Group = "아란", Id = 21121003, Name = "프리즈 스탠딩", Seconds = 300, Icon = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAACXBIWXMAAA7EAAAOxAGVKw4bAAAC/ElEQVR4nL1XgZXiIBDF92yAFrgS2BJyJXglaAluCbslmBK0BFOCKeFogRI8/sAAIRDjrc95T0MIzHz+DDOwFVO5i/fIhhs5gPvt9vct1j8+ft0ZBAMg44c/vZDSvbk/POjpGniL/Xinl/S01sYnNcPTiuxdpP7T+eps/SYQ29y47pQYRyMkRnvdQikprBGkQKMdjC2JbXQq5fX3n0MEMYkBrf2AXGiSMRHMOE7VgwTGBEaWAPr5074JgMDoRLDqceG7d4ONBoxZAOAWKC4jMV0FoJUKA0G7VySVjMrZLy1DMsQIk8CUQzpnVGs/H0xXAbDfdzstvr8HkS+463RkIGcitq1vw6gxYwQKym1YFBsgkDUAZXRPv5VI61RjlcOQ2lL6xQAY6wDTQ4irbU0JkJ/P+/h+/OpiG+xAusyPeZvGH9N4gMh1RfxBZgCu1+NiIP1ElJozHAFcb0d6wni51V4pbGcGIDc+DMVmfZl49zETEwC58dNpX93zLcFcKMVcqWoBTMlcHD77CGIGoDRei4NZT9jw2Nd9P7gA7ZyenD0qJJQdofP0tU8gZAEgoU0reiwygDcE4nIZJiBdOksBB70VldVtyEohSqnZN6yI6oNN25L68WPm5HxOLb80AUDylJmLT7m6GazldksZFPqmcxYBQDgWWOklGO20FktC81xd11RNLRFSm/IQABtnl+xcTbis3KZgwDhXwY2tMv0QgFdiyR3QAeMAAWm5iOchHlCCTcP/iwCWlK8RCjo6Tf0nA7y1MLHmAsQA+pRqx4JnQHoGGmNWxQC7ALLW/3keUQtp9SGAMiGx/+2aehVO197+kzEA8RQ3ElFxeM3Fb0HsQncMBwg6ZVshxROJ6FGEt3xfMib9xSJ8W5GIrG0fOlvFCA/sd0Q88yJDIRLWpraYszYBgIPn4dBTRXymGHnKVZoj5ywgEFEJywwKABvc1XA7QklmEC+TDEs07uLB3YrQ2jADBALXJRq4+1kSaot3GRvHX+6CTbgwvkPi9fwfJ0p4oZ7Jp1oAAAAASUVORK5CYII=" },
        new Entry { Group = "아란", Id = 21120007, Name = "콤보 배리어", Seconds = 240, Icon = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAACXBIWXMAAA7EAAAOxAGVKw4bAAADw0lEQVR4nL1X0bWjIBAl52wDvBLYEpISTAlYgpagJWgJWoKUEEoIJawlPEvIcsFBJMRkP/bNObvx6czcO5dh0F9sbw/2M3aii5jA4/t7w5/nORsphHC/CxvDPc6qj2LIvr5ODyJBBB73+59dUiGkT865B1yWHfBoVPCtzp/FkA3TjdXl1ZEAAVc5nHJJ2SLXJGoHrNtly9ipj2K8j2SysI4ribQHWFfcWKuvIYiSpsD3+939QvayLLNEYmDKm9oTATjBOf47Bb5e/T38dl3nJL/dbuxyueyI5PJkCaAKrB+YE+t58UuSVkwgiAE4DGuN+6lP2113RCA/ZzL0SFYBMgJPk96mDojsSrLj3tCg84JPHFN0nB1ZIOBYLV4FyEXgKXBZ984XWwuV47rulbvOEcE1lMhVvyOABOjauHIEu6TWCBj/zmffZVrrcG2M2YisZGlZHCHbF645lw+XIBCbbeLRsKIoAlBV+MEixZlxKGF9GNuIgOwQ9uSxOQJOTjZmqy/b0YEjcSeFBZesV55Q22vbiAXTBg1ml8MSqo1/Vo/axb9S4SMFfGUsgJcrII3W+HfmgrV1y6bGElNmF/9WgVfVY02pelQnJWfjOPq9v3hSnC9MQI22tc+lX5JlVcgSeaWClBWrcwrQkAF7NBjAh0ayUc8eAA1kRtYbrwx6sDp7QCjRK+3WH+CIJxUob1YBWLznabwCkMis5wqTZ6uC5tbHBHUUt+oIexIKT4ILdLk/GbFsad7qliEQK0ATDtuMArVVwE0/NGLVPFVixpqNqnU+he0DbEeKT/NmFSCg2AkS+jEtbLXCV2d3QU5OnAWFUs4f/cK5jwOJNG+WAEYm5MEaT9PkEsLqul5JFG5JAE6Shurtc9xHDJZkmbfKKQ/ywicdzU9LAPC4QiQAsWnKgzulbKXDGuf9/dRsmuYpV2/KXawjgFcqbA00RwwSV/YvBvBhGA5zKaU3AnQcpxWmlX1qKfhRrrdnwf+2QwImecult564MvKpbZ9s/TK9zZUlEAOkiRdtG6togs8QgZAPjE7Bo1yHCsQAcQDA447GM/KB0TP4KzsPsGVf5XpJgJKQxEOyJXNbMK6QcgDoKFe2CV/tcWJPQL099bDGZfRO2Ngph/v4JaA0F+0CwqqabiOAaZcDF+v0SqsEOIGmZIh02qxEAnlcUXUdCJyM0Q9jZjv7999wsQHsnZFPE72upy+hMGAZf1CdaAlOl8vvB77ZUoNUo51ahayekuDeq2eIUzr/RmQ/yRwm/oub8LR+MP6Ehc/zv/1f9VprrPGMAAAAAElFTkSuQmCC" },
        new Entry { Group = "마법사", Id = 2001002, Name = "매직 가드", Seconds = 600, Icon = "" },
        new Entry { Group = "마법사", Id = 2001003, Name = "매직 아머", Seconds = 400, Icon = "" },
        new Entry { Group = "마법사", Id = 2101001, Name = "메디테이션", Seconds = 200, Icon = "" },
        new Entry { Group = "마법사", Id = 2121004, Name = "인피니티", Seconds = 40, Cooldown = 600, Icon = "" },
        new Entry { Group = "마법사", Id = 2121002, Name = "마나 리플렉션", Seconds = 250, Icon = "" },
        new Entry { Group = "마법사", Id = 2121005, Name = "엘퀴네스", Seconds = 160, Icon = "" },
        new Entry { Group = "마법사", Id = 2221005, Name = "이프리트", Seconds = 160, Icon = "" },
        new Entry { Group = "배틀메이지", Id = 32121006, Name = "쉘터", Seconds = 40, Cooldown = 180, Icon = "" },   // 지속 40초 · 쿨 3분 (유저 2026-11-30 "일단"), 아이콘 = Downloads\쉘터.png
        new Entry { Group = "비숍", Id = 2301003, Name = "인빈서블", Seconds = 300, Icon = "" },
        new Entry { Group = "비숍", Id = 2301004, Name = "블레스", Seconds = 200, Icon = "" },
        new Entry { Group = "비숍", Id = 2311003, Name = "홀리 심볼", Seconds = 120, Icon = "" },
        new Entry { Group = "비숍", Id = 2311006, Name = "서먼 드래곤", Seconds = 140, Icon = "" },
        new Entry { Group = "비숍", Id = 2321003, Name = "바하뮤트", Seconds = 160, Icon = "" },
        new Entry { Group = "비숍", Id = 2321005, Name = "홀리 실드", Seconds = 40, Cooldown = 120, Icon = "" },
        new Entry { Group = "궁수", Id = 3001003, Name = "포커스", Seconds = 300, Icon = "" },
        new Entry { Group = "궁수", Id = 3101002, Name = "보우 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "궁수", Id = 3101004, Name = "소울 애로우", Seconds = 600, Icon = "" },
        new Entry { Group = "궁수", Id = 3201002, Name = "크로스보우 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "궁수", Id = 3121002, Name = "샤프 아이즈", Seconds = 300, Icon = "" },
        new Entry { Group = "궁수", Id = 3121008, Name = "집중", Seconds = 240, Cooldown = 360, Icon = "" },
        new Entry { Group = "궁수", Id = 3121006, Name = "피닉스", Seconds = 200, Icon = "" },
        new Entry { Group = "궁수", Id = 3221005, Name = "프리저", Seconds = 200, Icon = "" },
        new Entry { Group = "궁수", Id = 3121007, Name = "햄스트링", Seconds = 180, Icon = "" },
        new Entry { Group = "궁수", Id = 3221006, Name = "블라인드", Seconds = 180, Icon = "" },
        new Entry { Group = "도적", Id = 4001003, Name = "다크 사이트", Seconds = 200, Icon = "" },
        new Entry { Group = "도적", Id = 4101003, Name = "자벨린 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "도적", Id = 4101004, Name = "헤이스트", Seconds = 200, Icon = "" },
        new Entry { Group = "도적", Id = 4201002, Name = "대거 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "도적", Id = 4111001, Name = "메소 업", Seconds = 120, Icon = "" },
        new Entry { Group = "도적", Id = 4111002, Name = "쉐도우 파트너", Seconds = 180, Icon = "" },
        new Entry { Group = "도적", Id = 4211005, Name = "메소 가드", Seconds = 120, Icon = "" },
        new Entry { Group = "도적", Id = 4211003, Name = "픽파킷", Seconds = 180, Icon = "" },
        new Entry { Group = "도적", Id = 4121006, Name = "스피릿 자벨릿", Seconds = 120, Icon = "" },
        new Entry { Group = "도적", Id = 4221006, Name = "연막탄", Seconds = 60, Cooldown = 600, Icon = "" },
        new Entry { Group = "해적", Id = 5001005, Name = "대시", Seconds = 20, Icon = "" },
        new Entry { Group = "해적", Id = 5101006, Name = "너클 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "해적", Id = 5201003, Name = "건 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "해적", Id = 5111005, Name = "트랜스폼", Seconds = 120, Cooldown = 360, Icon = "" },
        new Entry { Group = "해적", Id = 5121003, Name = "슈퍼 트랜스폼", Seconds = 120, Cooldown = 240, Icon = "" },
        new Entry { Group = "해적", Id = 5121009, Name = "윈드 부스터", Seconds = 300, Icon = "" },
        new Entry { Group = "공통 4차", Id = 1121000, Name = "메이플 용사", Seconds = 900, Icon = "" },
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (1레벨)", Seconds = 0, Cooldown = 600, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (2레벨)", Seconds = 0, Cooldown = 540, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (3레벨)", Seconds = 0, Cooldown = 480, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (4레벨)", Seconds = 0, Cooldown = 420, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (5레벨)", Seconds = 0, Cooldown = 360, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "해적", Id = 5121010, Name = "타임 리프 (쿨타임)", Seconds = 0, Cooldown = 1200, Icon = "" },
        new Entry { Group = "비숍", Id = 2321006, Name = "리저렉션 (쿨타임)", Seconds = 0, Cooldown = 1800, Icon = "" },
        new Entry { Group = "보스 패턴", Id = 900128, Name = "유혹 (쿨타임)", Seconds = 0, Cooldown = 180, Icon = "" },   // 보스 유혹 3분 간격 = 쿨타임만 (유저 2026-11-30, 아이콘 = 유혹 이펙트 그림)
        new Entry { Group = "보스 패턴", Id = 900140, Name = "공반", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
        new Entry { Group = "보스 패턴", Id = 900141, Name = "마반", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
        new Entry { Group = "보스 패턴", Id = 900142, Name = "공마반", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
        new Entry { Group = "보스 패턴", Id = 900143, Name = "공무", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
        new Entry { Group = "보스 패턴", Id = 900144, Name = "마무", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
    };

    // ---- 사이트에 둔 버프 목록 (2026-11-30, 유저 ‘버프 목록은 사이트에 두고 쓰자, 사람들이 다시 안 받아도 되게’) ----
    // 프로그램이 켜질 때·버프 목록 창을 열 때 사이트 /data/buffs.txt 를 받아 %APPDATA%\MapleSquad\buffs_catalog.txt 에 저장하고 씀.
    // 아이콘은 /img/bufficons/<ID>.png 를 %APPDATA%\MapleSquad\icons 에 받아 둠. 못 받으면 위의 기본 목록(All)·기본 아이콘.
    static Entry[] remote;
    static readonly object gate = new object();
    static bool refreshing;
    // 사이트 목록 + 사이트에 아직 없는 묶음은 기본 목록에서 (2026-12-31: 프로그램에 아란을 넣었는데 사이트 목록이 옛것이라 안 보이던 것)
    public static Entry[] Current
    {
        get
        {
            var r = remote;
            if (r == null || r.Length == 0) return All;
            var groups = new System.Collections.Generic.HashSet<string>();
            foreach (var e in r) groups.Add(e.Group);
            var list = new System.Collections.Generic.List<Entry>(r);
            foreach (var e in All) if (!groups.Contains(e.Group)) list.Add(e);
            return list.ToArray();
        }
    }
    static string Dir { get { return System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), "MapleSquad"); } }
    static string CacheFile { get { return System.IO.Path.Combine(Dir, "buffs_catalog.txt"); } }
    static string IconDir { get { return System.IO.Path.Combine(Dir, "icons"); } }

    static Entry[] Parse(string text)
    {
        var list = new System.Collections.Generic.List<Entry>();
        foreach (var raw in text.Replace("\r", "").Split('\n'))
        {
            string line = raw.TrimStart((char)0xFEFF);
            if (line.Trim() == "" || line.StartsWith("#")) continue;
            var f = line.Split('\t');
            int id, sec, cool;
            if (f.Length < 5 || !int.TryParse(f[1].Trim(), out id) || !int.TryParse(f[3].Trim(), out sec) || !int.TryParse(f[4].Trim(), out cool)) continue;
            if (f[2].Trim() == "" || sec < 0 || cool < 0 || (sec == 0 && cool == 0)) continue;
            list.Add(new Entry { Group = f[0].Trim(), Id = id, Name = f[2].Trim(), Seconds = sec, Cooldown = cool, Icon = "" });
        }
        return list.ToArray();
    }

    // 저장해 둔 목록 먼저 (켜자마자 바로 쓰게), 그다음 사이트에서 새로 받음 (뒤에서)
    public static void Refresh(string site)
    {
        try { if (remote == null && System.IO.File.Exists(CacheFile)) remote = Parse(System.IO.File.ReadAllText(CacheFile, System.Text.Encoding.UTF8)); } catch { }
        lock (gate) { if (refreshing) return; refreshing = true; }
        System.Threading.ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                byte[] raw = GetBytes(site + "/data/buffs.txt");
                string text = raw == null ? null : System.Text.Encoding.UTF8.GetString(raw);
                var list = text == null ? null : Parse(text);
                if (list != null && list.Length > 0)
                {
                    remote = list;
                    try { System.IO.Directory.CreateDirectory(Dir); System.IO.File.WriteAllText(CacheFile, text, new System.Text.UTF8Encoding(false)); } catch { }
                    // 아이콘: 사이트 그림을 받아 둠 (하루 지난 것은 다시 — 사이트에서 그림을 바꿔도 따라감)
                    var done = new System.Collections.Generic.HashSet<int>();
                    foreach (var e in list)
                    {
                        if (e.Id <= 0 || !done.Add(e.Id)) continue;
                        string f = System.IO.Path.Combine(IconDir, e.Id + ".png");
                        try { if (System.IO.File.Exists(f) && (System.DateTime.Now - System.IO.File.GetLastWriteTime(f)).TotalHours < 24) continue; } catch { }
                        byte[] png = GetBytes(site + "/img/bufficons/" + e.Id + ".png");
                        if (png == null || png.Length < 8 || png[1] != 0x50) continue;   // PNG 아니면 버림
                        try { System.IO.Directory.CreateDirectory(IconDir); System.IO.File.WriteAllBytes(f, png); } catch { }
                        lock (cache) cache.Remove(e.Id);
                    }
                }
            }
            catch { }
            finally { lock (gate) refreshing = false; }
        });
    }

    static byte[] GetBytes(string url)
    {
        try
        {
            var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
            req.Timeout = 8000; req.ReadWriteTimeout = 8000; req.UserAgent = "MapleSquadKeys";
            using (var res = (System.Net.HttpWebResponse)req.GetResponse())
            using (var s = res.GetResponseStream())
            using (var ms = new System.IO.MemoryStream()) { s.CopyTo(ms); return (int)res.StatusCode == 200 ? ms.ToArray() : null; }
        }
        catch { return null; }
    }

    static readonly System.Collections.Generic.Dictionary<int, System.Drawing.Image> cache = new System.Collections.Generic.Dictionary<int, System.Drawing.Image>();
    public static System.Drawing.Image IconOf(int id)
    {
        if (id <= 0) return null;
        if (id == 2201001) id = 2101001;   // 메디테이션 (썬콜) → 하나로 합친 ‘메디테이션’ — 예전에 저장한 버프도 아이콘 보이게
        if (id == 3201004) id = 3101004;   // 소울 애로우 (석궁) → ‘소울 애로우’
        System.Drawing.Image img;
        lock (cache) if (cache.TryGetValue(id, out img)) return img;
        img = null;
        // 1) 사이트에서 받아 둔 그림 2) 프로그램에 들어 있는 기본 그림
        try
        {
            string f = System.IO.Path.Combine(IconDir, id + ".png");
            if (System.IO.File.Exists(f)) img = System.Drawing.Image.FromStream(new System.IO.MemoryStream(System.IO.File.ReadAllBytes(f)));
        }
        catch { img = null; }
        if (img == null)
            foreach (var e in All) if (e.Id == id && e.Icon != "")
                try { img = System.Drawing.Image.FromStream(new System.IO.MemoryStream(System.Convert.FromBase64String(e.Icon))); break; } catch { }
        lock (cache) cache[id] = img;
        return img;
    }
}
