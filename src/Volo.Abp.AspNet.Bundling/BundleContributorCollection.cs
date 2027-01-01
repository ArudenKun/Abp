using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Bundling;

public class BundleContributorCollection
{
    private readonly List<IBundleContributor> _contributors;

    public BundleContributorCollection()
    {
        _contributors = new List<IBundleContributor>();
    }

    public void Add(IBundleContributor contributor)
    {
        Check.NotNull(contributor, nameof(contributor));

        foreach (var dependedType in GetDirectDependencies(contributor.GetType()))
        {
            AddWithDependencies(dependedType);
        }

        _contributors.Add(contributor);
    }

    public void Add<TContributor>()
        where TContributor : IBundleContributor, new()
    {
        Add(typeof(TContributor));
    }

    public void Add(Type contributorType)
    {
        Check.NotNull(contributorType, nameof(contributorType));
        AddWithDependencies(contributorType);
    }

    public void Replace<TSourceContributor, TDestinationContributor>(bool includeDependencies = false)
        where TSourceContributor : IBundleContributor, new()
        where TDestinationContributor : IBundleContributor, new()
    {
        Replace(typeof(TSourceContributor), typeof(TDestinationContributor), includeDependencies);
    }

    public void Replace(Type sourceContributorType, Type destinationContributorType, bool includeDependencies = false)
    {
        Check.NotNull(sourceContributorType, nameof(sourceContributorType));
        Check.NotNull(destinationContributorType, nameof(destinationContributorType));

        if (!includeDependencies)
        {
            for (var i = 0; i < _contributors.Count; i++)
            {
                if (_contributors[i].GetType() == sourceContributorType)
                {
                    _contributors[i] = (IBundleContributor)Activator.CreateInstance(destinationContributorType)!;
                }
            }
        }
        else
        {
            RemoveWithDependencies(sourceContributorType);
            Add(destinationContributorType);
        }
    }

    public void Remove<TContributor>(bool includeDependencies = false)
        where TContributor : IBundleContributor, new()
    {
        if (!includeDependencies)
        {
            _contributors.RemoveAll(contributor => contributor.GetType() == typeof(TContributor));
        }
        else
        {
            RemoveWithDependencies(typeof(TContributor));
        }
    }

    public void RemoveBundleFile(string fileName)
    {
        RemoveBundleFile(new[] { fileName });
    }

    public void RemoveBundleFile(string[] fileNames)
    {
        var contributors = _contributors
            .OfType<BundleFileContributor>()
            .Where(contributor => contributor.Files.Any(file =>
                fileNames.Any(name => name.Equals(file.FileName, StringComparison.OrdinalIgnoreCase))))
            .ToList();

        foreach (var contributor in contributors)
        {
            contributor.Files.RemoveAll(file =>
                fileNames.Any(name => name.Equals(file.FileName, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public void RemoveBundleFile(Func<string, bool> predicate)
    {
        foreach (var contributor in _contributors.OfType<BundleFileContributor>().ToList())
        {
            contributor.Files.RemoveAll(file => predicate(file.FileName));
        }
    }

    public IReadOnlyList<IBundleContributor> GetAll()
    {
        return _contributors.ToList();
    }

    private void AddWithDependencies(Type contributorType)
    {
        if (IsAlreadyAdded(contributorType))
        {
            return;
        }

        foreach (var dependedType in GetDirectDependencies(contributorType))
        {
            AddWithDependencies(dependedType);
        }

        AddInstanceToContributors(contributorType);
    }

    private void RemoveWithDependencies(Type contributorType)
    {
        foreach (var dependedType in GetDirectDependencies(contributorType))
        {
            RemoveWithDependencies(dependedType);
        }

        _contributors.RemoveAll(contributor => contributor.GetType() == contributorType);
    }

    private static IEnumerable<Type> GetDirectDependencies(Type contributorType)
    {
        return contributorType
            .GetCustomAttributes(true)
            .OfType<IDependedTypesProvider>()
            .SelectMany(attribute => attribute.GetDependedTypes());
    }

    private bool IsAlreadyAdded(Type contributorType)
    {
        return _contributors.Any(contributor => contributor.GetType() == contributorType);
    }

    private void AddInstanceToContributors(Type contributorType)
    {
        if (!typeof(IBundleContributor).IsAssignableFrom(contributorType))
        {
            throw new AbpException(
                $"Given {nameof(contributorType)} ({contributorType.AssemblyQualifiedName}) should implement the {typeof(IBundleContributor).AssemblyQualifiedName} interface!"
            );
        }

        try
        {
            _contributors.Add((IBundleContributor)Activator.CreateInstance(contributorType)!);
        }
        catch (Exception ex)
        {
            throw new AbpException($"Can not instantiate {contributorType.AssemblyQualifiedName}", ex);
        }
    }
}
