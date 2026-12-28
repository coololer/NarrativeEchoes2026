using System.Runtime.CompilerServices;

// 拆分 asmdef 前 Editor 与 Tests 同属预定义程序集 Assembly-CSharp-Editor，
// 测试可直接读取 DuskCourtNarrativeBuilder 等 internal 构建入口的常量；
// 拆开后 Editor 与 Tests 是两个程序集，这里显式把 Editor 的 internal 开放给测试程序集。
[assembly: InternalsVisibleTo("NarrativeEchoes.Tests.Editor")]
