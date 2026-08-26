using System;

namespace centralita.Core.Services;

public interface IViewModelFactory
{
    T Create<T>() where T : class;
}
