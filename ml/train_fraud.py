# ml/train_fraud.py
import json, numpy as np, pandas as pd
from sklearn.model_selection import train_test_split
from sklearn.preprocessing import OneHotEncoder
from sklearn.compose import ColumnTransformer
from sklearn.pipeline import Pipeline
from sklearn.linear_model import LogisticRegression
from skl2onnx import convert_sklearn
from skl2onnx.common.data_types import FloatTensorType

# 1) Load data
df = pd.read_csv("data.csv")

# 2) Basic features
df["step_mod_24"] = df["step"] % 24
df["delta_org"] = df["oldbalanceOrg"] - df["newbalanceOrig"]
df["delta_dst"] = df["newbalanceDest"] - df["oldbalanceDest"]
df["ratio_amt_old"] = df["amount"] / (df["oldbalanceOrg"].replace(0, np.nan))
df["ratio_amt_old"].replace([np.inf, -np.inf], 0, inplace=True)
df["ratio_amt_old"].fillna(0, inplace=True)
df["err_org"] = (df["oldbalanceOrg"] - df["amount"] - df["newbalanceOrig"]).abs()
df["err_dst"] = (df["oldbalanceDest"] + df["amount"] - df["newbalanceDest"]).abs()
df["is_to_merchant"] = df["nameDest"].str.startswith("M").astype(int)

num_cols = [
    "step_mod_24","amount","oldbalanceOrg","newbalanceOrig",
    "oldbalanceDest","newbalanceDest","delta_org","delta_dst",
    "ratio_amt_old","err_org","err_dst","is_to_merchant"
]
cat_cols = ["type"]

X = df[num_cols + cat_cols]
y = df["isFraud"].astype(int)

# 3) Pipeline: OneHot(type) + LogisticRegression
ct = ColumnTransformer(
    transformers=[("type_oh", OneHotEncoder(handle_unknown="ignore"), ["type"])],
    remainder="passthrough"
)

clf = LogisticRegression(max_iter=200, class_weight="balanced", n_jobs=None, solver="liblinear")
pipe = Pipeline(steps=[("prep", ct), ("clf", clf)])

X_train, X_test, y_train, y_test = train_test_split(X, y, stratify=y, test_size=0.2, random_state=42)
pipe.fit(X_train, y_train)

print("Train score:", pipe.score(X_train, y_train))
print("Test  score:", pipe.score(X_test, y_test))

# 4) Export ONNX
# Tính input dim sau OneHot
oh = pipe.named_steps["prep"].transformers_[0][1]  # OneHotEncoder
n_type = len(oh.get_feature_names_out())
input_dim = n_type + len(num_cols)

initial_type = [("input", FloatTensorType([None, input_dim]))]
onnx_model = convert_sklearn(pipe, initial_types=initial_type, options=None)
with open("model.onnx", "wb") as f:
    f.write(onnx_model.SerializeToString())

# 5) Lưu feature order để service build vector đúng thứ tự
feature_order = list(oh.get_feature_names_out()) + num_cols
with open("feature_order.json", "w") as f:
    json.dump(feature_order, f, indent=2)

print("Saved: model.onnx, feature_order.json")
