using VoidsLibrary.Interface;

namespace VoidsLibrary.ChartObject;

/// <summary>地面长条 Hold 的契约 / Contract of a ground hold note.</summary>
public interface IHold : IVoidable, ICloneable, ILaneObject, IDurationalObject;
