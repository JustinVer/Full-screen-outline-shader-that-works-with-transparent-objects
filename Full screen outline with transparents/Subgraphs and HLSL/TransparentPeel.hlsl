#ifndef TRANSPARENT_PEEL_INCLUDED
#define TRANSPARENT_PEEL_INCLUDED

//Function that checks if a value should be peeled, returns 1 if the value should be kept, o if not.
//Can use the valid as the alpha and set the clip threshold to 0.5 to clip any pixels that are not valid.
void CheckTransparentPeel_float(float CurrentID, float CurrentDepth, float4 PreviousMask, float SceneDepth, out float Valid)
{
    bool previousExists = PreviousMask.r > 0.5;
    bool behindPrevious = CurrentDepth > PreviousMask.g + 0.00001;
    bool differentObject = abs(CurrentID - PreviousMask.r) > 0.5;
    bool inFrontOfOpaque = CurrentDepth < SceneDepth - 0.00001;
    
    Valid = previousExists && behindPrevious && differentObject && inFrontOfOpaque ? 1.0 : 0.0;
}

#endif