
- [ ] ability to soften block-based weight
- [ ] ability to soften input merge to allow tags that only appear in one input
    - if probability is 0, we can use a min-probability before/after merge
- [ ] additional trained graph that is based on distance from start
    - probably needs softer weighting to not destroy variety
- [ ] additional trained graph that is based on distance from end
    - can be used to guide generation to more naturally follow a certain length
    - probably needs softer weighting
    - maybe needs to be percentage based via bucketing to not be as dependent on input block lengths