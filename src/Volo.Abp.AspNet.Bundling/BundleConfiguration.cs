using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Volo.Abp;

namespace Volo.Abp.AspNet.Bundling;

public class BundleConfiguration
{
    public string Name { get; }

    public BundleContributorCollection Contributors { get; }

    public List<string> BaseBundles { get; }

    public BundleConfiguration(string name)
    {
        Name = name;
        Contributors = new BundleContributorCollection();
        BaseBundles = new List<string>();
    }
}

public class BundleConfigurationCollection
{
    private readonly ConcurrentDictionary<string, BundleConfiguration> _bundles;
    private readonly ConcurrentDictionary<string, List<Action<BundleConfiguration>>> _lazyBundleConfigurationActions;
    private readonly List<Action<BundleConfiguration>> _lazyAllBundleConfigurationActions;

    public BundleConfigurationCollection()
    {
        _bundles = new ConcurrentDictionary<string, BundleConfiguration>();
        _lazyBundleConfigurationActions =
            new ConcurrentDictionary<string, List<Action<BundleConfiguration>>>();
        _lazyAllBundleConfigurationActions = new List<Action<BundleConfiguration>>();
    }

    public BundleConfigurationCollection Add(
        string bundleName,
        Action<BundleConfiguration>? configureAction = null)
    {
        if (!TryAdd(bundleName, configureAction))
        {
            throw new AbpException($"There is already a bundle added with given {nameof(bundleName)}: {bundleName}");
        }

        return this;
    }

    public bool TryAdd(
        string bundleName,
        Action<BundleConfiguration>? configureAction = null,
        bool overrideIfExists = false)
    {
        Check.NotNull(bundleName, nameof(bundleName));

        if (overrideIfExists)
        {
            _bundles[bundleName] = CreateBundle(bundleName, configureAction);
            return true;
        }

        if (_bundles.ContainsKey(bundleName))
        {
            return false;
        }

        var bundle = CreateBundle(bundleName, configureAction);
        return _bundles.TryAdd(bundleName, bundle);
    }

    private BundleConfiguration CreateBundle(string bundleName, Action<BundleConfiguration>? configureAction)
    {
        var bundle = new BundleConfiguration(bundleName);
        configureAction?.Invoke(bundle);

        if (_lazyBundleConfigurationActions.TryGetValue(bundleName, out var configurationActions))
        {
            lock (configurationActions)
            {
                configurationActions.ForEach(action => action.Invoke(bundle));
            }
        }

        lock (_lazyAllBundleConfigurationActions)
        {
            _lazyAllBundleConfigurationActions.ForEach(action => action.Invoke(bundle));
        }

        return bundle;
    }

    public BundleConfigurationCollection Configure(
        string bundleName,
        Action<BundleConfiguration> configureAction)
    {
        Check.NotNull(bundleName, nameof(bundleName));
        Check.NotNull(configureAction, nameof(configureAction));

        if (_bundles.TryGetValue(bundleName, out var bundle))
        {
            configureAction.Invoke(bundle);
        }
        else
        {
            var actions = _lazyBundleConfigurationActions.GetOrAdd(
                bundleName,
                _ => new List<Action<BundleConfiguration>>()
            );
            lock (actions)
            {
                actions.Add(configureAction);
            }
        }

        return this;
    }

    public BundleConfigurationCollection ConfigureAll(Action<BundleConfiguration> configureAction)
    {
        Check.NotNull(configureAction, nameof(configureAction));

        foreach (var bundle in _bundles)
        {
            configureAction.Invoke(bundle.Value);
        }

        lock (_lazyAllBundleConfigurationActions)
        {
            _lazyAllBundleConfigurationActions.Add(configureAction);
        }

        return this;
    }

    public BundleConfiguration Get(string bundleName)
    {
        Check.NotNull(bundleName, nameof(bundleName));

        if (!_bundles.TryGetValue(bundleName, out var bundle))
        {
            throw new AbpException($"There is no bundle with given {nameof(bundleName)}: {bundleName}");
        }

        return bundle;
    }

    public bool TryGet(string bundleName, out BundleConfiguration? bundle)
    {
        return _bundles.TryGetValue(bundleName, out bundle);
    }
}
